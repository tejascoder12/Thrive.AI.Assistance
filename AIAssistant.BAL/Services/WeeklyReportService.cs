using System.Text.Json;
using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Helpers;
using AIAssistant.BAL.Services.AI;
using AIAssistant.DAL.Data;
using AIAssistant.DAL.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AIAssistant.BAL.Services
{
    /// <summary>
    /// Aggregates the user's last-7-day stats (user-local Monday..Sunday) and asks
    /// the LLM for an analysis + actionable suggestions. Falls back to a rule-based
    /// summary when no AI provider is available so a report always exists.
    /// </summary>
    public class WeeklyReportService : IWeeklyReportService
    {
        private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

        private readonly AppDbContext _db;
        private readonly IAiRouter _ai;
        private readonly IActivityService _activity;
        private readonly IGoalService _goals;
        private readonly ClientContext _client;
        private readonly ILogger<WeeklyReportService> _log;

        public WeeklyReportService(
            AppDbContext db,
            IAiRouter ai,
            IActivityService activity,
            IGoalService goals,
            ClientContext client,
            ILogger<WeeklyReportService> log)
        {
            _db = db;
            _ai = ai;
            _activity = activity;
            _goals = goals;
            _client = client;
            _log = log;
        }

        public async Task<WeeklyReportDto?> GetLatestAsync(int userId, CancellationToken ct = default)
        {
            var row = await _db.WeeklyReports.AsNoTracking()
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.WeekStartDate)
                .FirstOrDefaultAsync(ct);
            return row == null ? null : Map(row);
        }

        public async Task<List<WeeklyReportListItemDto>> ListAsync(int userId, int limit = 12, CancellationToken ct = default)
        {
            limit = Math.Clamp(limit, 1, 52);
            return await _db.WeeklyReports.AsNoTracking()
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.WeekStartDate)
                .Take(limit)
                .Select(r => new WeeklyReportListItemDto
                {
                    Id = r.Id,
                    WeekStartDate = r.WeekStartDate,
                    GeneratedAt = r.GeneratedAt,
                })
                .ToListAsync(ct);
        }

        public async Task<bool> ExistsForCurrentWeekAsync(int userId, CancellationToken ct = default)
        {
            var offset = await ResolveOffsetAsync(userId, ct);
            var weekStart = CurrentLocalWeekStart(offset);
            return await _db.WeeklyReports.AnyAsync(
                r => r.UserId == userId && r.WeekStartDate == weekStart, ct);
        }

        public async Task<WeeklyReportDto> GenerateAsync(int userId, bool force = false, CancellationToken ct = default)
        {
            var offset = await ResolveOffsetAsync(userId, ct);
            var weekStart = CurrentLocalWeekStart(offset);

            var existing = await _db.WeeklyReports.FirstOrDefaultAsync(
                r => r.UserId == userId && r.WeekStartDate == weekStart, ct);
            if (existing != null && !force)
                return Map(existing);

            var stats = await BuildStatsAsync(userId, weekStart, offset, ct);
            var (analysis, suggestions, provider, model) = await AnalyzeAsync(stats, ct);

            if (existing == null)
            {
                existing = new WeeklyReport { UserId = userId, WeekStartDate = weekStart };
                _db.WeeklyReports.Add(existing);
            }
            existing.StatsJson = JsonSerializer.Serialize(stats, JsonOpts);
            existing.AnalysisText = analysis;
            existing.SuggestionsJson = JsonSerializer.Serialize(suggestions, JsonOpts);
            existing.Provider = provider;
            existing.Model = model;
            existing.GeneratedAt = DateTime.UtcNow;

            // Surface the suggestions through the existing recommendation table so
            // the dashboard insights card picks them up.
            foreach (var s in suggestions)
            {
                _db.AIRecommendations.Add(new AIRecommendation
                {
                    UserId = userId,
                    Category = s.Category,
                    Suggestion = s.Text,
                    Priority = s.Priority,
                });
            }

            await _db.SaveChangesAsync(ct);
            return Map(existing);
        }

        // ── Stats aggregation ────────────────────────────────────────────────

        private async Task<WeeklyStatsDto> BuildStatsAsync(int userId, DateTime weekStartLocal, int offset, CancellationToken ct)
        {
            // Window in UTC for querying UTC-stamped logs.
            var utcStart = weekStartLocal.AddMinutes(-offset);
            var utcEnd = utcStart.AddDays(7);
            var prevUtcStart = utcStart.AddDays(-7);

            var stats = new WeeklyStatsDto
            {
                WeekStartDate = weekStartLocal,
                WeekEndDate = weekStartLocal.AddDays(6),
                DayLabels = Enumerable.Range(0, 7)
                    .Select(i => weekStartLocal.AddDays(i).ToString("ddd"))
                    .ToList(),
                StudyMinutesPerDay = new List<int>(new int[7]),
                RunKmPerDay = new List<double>(new double[7]),
                SleepMinutesPerDay = new List<int>(new int[7]),
                CaloriesPerDay = new List<int>(new int[7]),
                JunkCountPerDay = new List<int>(new int[7]),
                ProductivityScorePerDay = new List<int>(new int[7]),
            };

            int DayIndex(DateTime utcStamp)
            {
                var idx = (int)(utcStamp.AddMinutes(offset).Date - weekStartLocal).TotalDays;
                return Math.Clamp(idx, 0, 6);
            }

            var studies = await _db.StudyLogs.AsNoTracking()
                .Where(s => s.UserId == userId && s.SessionStart >= utcStart && s.SessionStart < utcEnd)
                .ToListAsync(ct);
            foreach (var s in studies)
                stats.StudyMinutesPerDay[DayIndex(s.SessionStart)] += s.DurationMinutes;
            stats.TotalStudyMinutes = studies.Sum(s => s.DurationMinutes);
            stats.AverageFocus = studies.Count == 0 ? 0 : Math.Round(studies.Average(s => (double)s.FocusScore), 1);
            stats.TopSubject = studies
                .GroupBy(s => s.Subject)
                .OrderByDescending(g => g.Sum(x => x.DurationMinutes))
                .FirstOrDefault()?.Key;

            var runs = await _db.RunLogs.AsNoTracking()
                .Where(r => r.UserId == userId && r.RunDate >= utcStart && r.RunDate < utcEnd)
                .ToListAsync(ct);
            foreach (var r in runs)
                stats.RunKmPerDay[DayIndex(r.RunDate)] += r.DistanceKm;
            stats.RunKmPerDay = stats.RunKmPerDay.Select(v => Math.Round(v, 2)).ToList();
            stats.TotalRunKm = Math.Round(runs.Sum(r => r.DistanceKm), 2);

            var sleeps = await _db.SleepLogs.AsNoTracking()
                .Where(s => s.UserId == userId && s.WakeTime >= utcStart && s.WakeTime < utcEnd)
                .ToListAsync(ct);
            foreach (var s in sleeps)
                stats.SleepMinutesPerDay[DayIndex(s.WakeTime)] += s.DurationMinutes;
            stats.AverageSleepMinutes = sleeps.Count == 0 ? 0 : (int)sleeps.Average(s => s.DurationMinutes);
            stats.AverageSleepQuality = sleeps.Count == 0 ? 0 : Math.Round(sleeps.Average(s => (double)s.QualityScore), 1);

            var foods = await _db.FoodLogs.AsNoTracking()
                .Where(f => f.UserId == userId && f.LoggedAt >= utcStart && f.LoggedAt < utcEnd)
                .ToListAsync(ct);
            foreach (var f in foods)
            {
                var i = DayIndex(f.LoggedAt);
                stats.CaloriesPerDay[i] += f.Calories;
                if (f.IsJunk) stats.JunkCountPerDay[i]++;
            }
            stats.TotalCalories = foods.Sum(f => f.Calories);
            stats.TotalJunkCount = foods.Count(f => f.IsJunk);

            var reminders = await _db.Reminders.AsNoTracking()
                .Where(r => r.UserId == userId && r.RemindAt >= utcStart && r.RemindAt < utcEnd)
                .ToListAsync(ct);
            stats.RemindersCompleted = reminders.Count(r => r.IsCompleted);
            stats.RemindersMissed = reminders.Count(r => !r.IsCompleted && r.IsTriggered);

            // Productivity: prefer the precomputed DailySummary rows (local dates);
            // fall back to on-the-fly scoring for days that have no row yet.
            var summaries = await _db.DailySummaries.AsNoTracking()
                .Where(d => d.UserId == userId && d.Date >= weekStartLocal && d.Date < weekStartLocal.AddDays(7))
                .ToListAsync(ct);
            for (var i = 0; i < 7; i++)
            {
                var dayLocal = weekStartLocal.AddDays(i);
                var row = summaries.FirstOrDefault(d => d.Date.Date == dayLocal.Date);
                if (row != null)
                {
                    stats.ProductivityScorePerDay[i] = row.ProductivityScore;
                }
                else if (dayLocal <= DateTime.UtcNow.AddMinutes(offset).Date)
                {
                    var score = await _activity.GetProductivityScoreAsync(userId, dayLocal.AddMinutes(-offset));
                    stats.ProductivityScorePerDay[i] = score.Score;
                }
            }
            var scoredDays = stats.ProductivityScorePerDay.Where(s => s > 0).ToList();
            stats.AverageProductivityScore = scoredDays.Count == 0 ? 0 : (int)scoredDays.Average();

            // Previous week totals for deltas.
            stats.PrevWeekStudyMinutes = await _db.StudyLogs
                .Where(s => s.UserId == userId && s.SessionStart >= prevUtcStart && s.SessionStart < utcStart)
                .SumAsync(s => (int?)s.DurationMinutes, ct) ?? 0;
            stats.PrevWeekRunKm = Math.Round(await _db.RunLogs
                .Where(r => r.UserId == userId && r.RunDate >= prevUtcStart && r.RunDate < utcStart)
                .SumAsync(r => (double?)r.DistanceKm, ct) ?? 0, 2);
            var prevSleeps = await _db.SleepLogs
                .Where(s => s.UserId == userId && s.WakeTime >= prevUtcStart && s.WakeTime < utcStart)
                .Select(s => s.DurationMinutes)
                .ToListAsync(ct);
            stats.PrevWeekAverageSleepMinutes = prevSleeps.Count == 0 ? 0 : (int)prevSleeps.Average();
            stats.PrevWeekJunkCount = await _db.FoodLogs
                .CountAsync(f => f.UserId == userId && f.IsJunk && f.LoggedAt >= prevUtcStart && f.LoggedAt < utcStart, ct);

            try { stats.Goals = await _goals.GetProgressAsync(userId, ct); }
            catch { stats.Goals = new List<GoalProgressDto>(); }

            return stats;
        }

        // ── AI analysis ──────────────────────────────────────────────────────

        private const string AnalysisSystemPrompt = @"You are a friendly personal productivity coach. You receive ONE JSON object with a user's last-7-day stats: per-day arrays (index 0 = Monday), weekly totals, and previous-week totals for comparison.

Return ONLY a single JSON object, no prose, no markdown fence:
{
  ""analysis"": ""120-180 word friendly second-person summary of the week: highlight trends, the best day, and week-over-week changes, citing concrete numbers from the data"",
  ""suggestions"": [
    { ""category"": ""Study"" | ""Health"" | ""Food"" | ""Sleep"" | ""Productivity"",
      ""text"": ""one concrete, actionable suggestion for next week"",
      ""priority"": ""High"" | ""Medium"" | ""Low"" }
  ]
}

Rules:
- Exactly 3 to 5 suggestions.
- Be specific — cite the user's actual numbers, never invent data.
- When the input includes goals, reference goal progress (e.g. ""you hit 80% of your study goal"") and aim at least one suggestion at the most-behind goal.
- Encouraging tone, never guilt-trip. No medical claims.";

        private async Task<(string Analysis, List<WeeklySuggestionDto> Suggestions, string Provider, string Model)>
            AnalyzeAsync(WeeklyStatsDto stats, CancellationToken ct)
        {
            var statsJson = JsonSerializer.Serialize(stats, JsonOpts);
            try
            {
                var ai = await _ai.ChatJsonAsync(AnalysisSystemPrompt, statsJson, ct);
                using var doc = JsonDocument.Parse(JsonText.Extract(ai.Content));
                var root = doc.RootElement;
                var analysis = root.TryGetProperty("analysis", out var a) ? a.GetString() : null;
                var suggestions = new List<WeeklySuggestionDto>();
                if (root.TryGetProperty("suggestions", out var arr) && arr.ValueKind == JsonValueKind.Array)
                {
                    foreach (var el in arr.EnumerateArray())
                    {
                        var text = el.TryGetProperty("text", out var t) ? t.GetString() : null;
                        if (string.IsNullOrWhiteSpace(text)) continue;
                        suggestions.Add(new WeeklySuggestionDto
                        {
                            Category = el.TryGetProperty("category", out var c) ? c.GetString() ?? "Productivity" : "Productivity",
                            Text = text!,
                            Priority = el.TryGetProperty("priority", out var p) ? p.GetString() ?? "Medium" : "Medium",
                        });
                    }
                }
                if (!string.IsNullOrWhiteSpace(analysis) && suggestions.Count > 0)
                    return (analysis!, suggestions.Take(5).ToList(), ai.ProviderName, ai.Model);

                _log.LogWarning("Weekly-report LLM response missing fields; using rule-based fallback.");
            }
            catch (Exception ex)
            {
                _log.LogWarning(ex, "Weekly-report LLM analysis failed; using rule-based fallback.");
            }
            return BuildFallback(stats);
        }

        /// <summary>Deterministic analysis used when no AI provider is reachable.</summary>
        private static (string, List<WeeklySuggestionDto>, string, string) BuildFallback(WeeklyStatsDto s)
        {
            var studyDelta = s.TotalStudyMinutes - s.PrevWeekStudyMinutes;
            var runDelta = s.TotalRunKm - s.PrevWeekRunKm;
            var bestDayIdx = s.ProductivityScorePerDay.IndexOf(s.ProductivityScorePerDay.Max());

            var analysis =
                $"This week you studied {s.TotalStudyMinutes} minutes" +
                (s.TopSubject != null ? $" (mostly {s.TopSubject})" : "") +
                $", which is {(studyDelta >= 0 ? "up" : "down")} {Math.Abs(studyDelta)} minutes vs last week. " +
                $"You ran {s.TotalRunKm:0.##} km ({(runDelta >= 0 ? "+" : "")}{runDelta:0.##} km vs last week) " +
                $"and averaged {s.AverageSleepMinutes / 60}h {s.AverageSleepMinutes % 60}m of sleep. " +
                $"Junk food entries: {s.TotalJunkCount} (last week {s.PrevWeekJunkCount}). " +
                $"You completed {s.RemindersCompleted} reminders and missed {s.RemindersMissed}. " +
                (bestDayIdx >= 0 && s.ProductivityScorePerDay[bestDayIdx] > 0
                    ? $"Your most productive day was {s.DayLabels[bestDayIdx]} with a score of {s.ProductivityScorePerDay[bestDayIdx]}."
                    : "Log a bit more next week for a fuller picture.");

            var suggestions = new List<WeeklySuggestionDto>();
            if (s.TotalStudyMinutes < s.PrevWeekStudyMinutes)
                suggestions.Add(new WeeklySuggestionDto { Category = "Study", Text = $"Study dipped {Math.Abs(studyDelta)} min vs last week — schedule two fixed 45-min blocks early in the week.", Priority = "High" });
            if (s.AverageSleepMinutes > 0 && s.AverageSleepMinutes < 420)
                suggestions.Add(new WeeklySuggestionDto { Category = "Sleep", Text = $"Average sleep was {s.AverageSleepMinutes / 60}h {s.AverageSleepMinutes % 60}m — target 7h+ by moving bedtime 30 min earlier.", Priority = "High" });
            if (s.TotalJunkCount > s.PrevWeekJunkCount)
                suggestions.Add(new WeeklySuggestionDto { Category = "Food", Text = $"Junk entries rose to {s.TotalJunkCount} — swap one snack a day for fruit.", Priority = "Medium" });
            if (s.TotalRunKm < 10)
                suggestions.Add(new WeeklySuggestionDto { Category = "Health", Text = $"You ran {s.TotalRunKm:0.##} km — add one easy 20-min run to pass 10 km next week.", Priority = "Medium" });
            if (s.RemindersMissed > s.RemindersCompleted)
                suggestions.Add(new WeeklySuggestionDto { Category = "Productivity", Text = $"You missed {s.RemindersMissed} reminders — try snoozing instead of ignoring so tasks resurface.", Priority = "Medium" });
            if (suggestions.Count == 0)
                suggestions.Add(new WeeklySuggestionDto { Category = "Productivity", Text = "Solid week — keep the same rhythm and try beating this week's study total by 10%.", Priority = "Low" });

            return (analysis, suggestions.Take(5).ToList(), "rules", "fallback-v1");
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        private async Task<int> ResolveOffsetAsync(int userId, CancellationToken ct)
        {
            if (_client.TimezoneOffsetMinutes.HasValue) return _client.TimezoneOffsetMinutes.Value;
            return await _db.Users.Where(u => u.Id == userId)
                .Select(u => (int?)u.TimezoneOffsetMinutes)
                .FirstOrDefaultAsync(ct) ?? 0;
        }

        /// <summary>Monday 00:00 of the user's current local week (stored Kind=Utc for Npgsql).</summary>
        internal static DateTime CurrentLocalWeekStart(int offsetMinutes)
        {
            var localToday = DateTime.UtcNow.AddMinutes(offsetMinutes).Date;
            var daysSinceMonday = ((int)localToday.DayOfWeek + 6) % 7;
            return DateTime.SpecifyKind(localToday.AddDays(-daysSinceMonday), DateTimeKind.Utc);
        }

        private static WeeklyReportDto Map(WeeklyReport r)
        {
            WeeklyStatsDto stats;
            List<WeeklySuggestionDto> suggestions;
            try { stats = JsonSerializer.Deserialize<WeeklyStatsDto>(r.StatsJson, JsonOpts) ?? new(); }
            catch { stats = new WeeklyStatsDto(); }
            try { suggestions = JsonSerializer.Deserialize<List<WeeklySuggestionDto>>(r.SuggestionsJson, JsonOpts) ?? new(); }
            catch { suggestions = new List<WeeklySuggestionDto>(); }

            return new WeeklyReportDto
            {
                Id = r.Id,
                WeekStartDate = r.WeekStartDate,
                Stats = stats,
                Analysis = r.AnalysisText,
                Suggestions = suggestions,
                Provider = r.Provider,
                GeneratedAt = r.GeneratedAt,
            };
        }
    }
}
