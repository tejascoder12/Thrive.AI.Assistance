using System.Globalization;
using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Helpers;
using AIAssistant.BAL.Services.Nutrition;
using AIAssistant.DAL.Data;
using Microsoft.EntityFrameworkCore;

namespace AIAssistant.BAL.Services
{
    /// <summary>
    /// Aggregates logs into the analytics dashboard: calories consumed vs burned,
    /// activity/water/weight trends, and highlights — all bucketed to the user's
    /// local timezone and filterable by Today/Week/Month/Year.
    /// </summary>
    public class AnalyticsService : IAnalyticsService
    {
        private readonly AppDbContext _db;
        private readonly ClientContext _client;

        public AnalyticsService(AppDbContext db, ClientContext client)
        {
            _db = db;
            _client = client;
        }

        public async Task<AnalyticsDto> GetAsync(int userId, string period, CancellationToken ct = default)
        {
            period = (period ?? "week").Trim().ToLowerInvariant();

            var user = await _db.Users.AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new { u.TimezoneOffsetMinutes, u.WeightKg, u.Age, u.Gender })
                .FirstOrDefaultAsync(ct);
            var offset = _client.TimezoneOffsetMinutes ?? user?.TimezoneOffsetMinutes ?? 0;

            var localToday = DateTime.UtcNow.AddMinutes(offset).Date;
            var (localStart, bucket) = period switch
            {
                "today" => (localToday, Bucket.Day),
                "month" => (localToday.AddDays(-29), Bucket.Day),
                "year" => (new DateTime(localToday.Year, 1, 1), Bucket.Month),
                _ => (localToday.AddDays(-6), Bucket.Day),          // week
            };
            var localEnd = localToday.AddDays(1);
            var utcStart = DateTime.SpecifyKind(localStart.AddMinutes(-offset), DateTimeKind.Utc);
            var utcEnd = DateTime.SpecifyKind(localEnd.AddMinutes(-offset), DateTimeKind.Utc);

            DateTime LocalDay(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Unspecified).AddMinutes(offset).Date;

            // ── Pull raw rows for the window (one query each) ──────────────────
            var foods = await _db.FoodLogs.AsNoTracking()
                .Where(f => f.UserId == userId && f.LoggedAt >= utcStart && f.LoggedAt < utcEnd)
                .Select(f => new { f.LoggedAt, f.Calories, f.FoodName }).ToListAsync(ct);
            var runs = await _db.RunLogs.AsNoTracking()
                .Where(r => r.UserId == userId && r.RunDate >= utcStart && r.RunDate < utcEnd)
                .Select(r => new { r.RunDate, r.Calories, r.DistanceKm, r.DurationMinutes }).ToListAsync(ct);
            var acts = await _db.ActivityLogs.AsNoTracking()
                .Where(a => a.UserId == userId && a.StartTime >= utcStart && a.StartTime < utcEnd)
                .Select(a => new { a.StartTime, a.Type, a.DurationMinutes }).ToListAsync(ct);
            var studies = await _db.StudyLogs.AsNoTracking()
                .Where(s => s.UserId == userId && s.SessionStart >= utcStart && s.SessionStart < utcEnd)
                .Select(s => new { s.SessionStart, s.DurationMinutes }).ToListAsync(ct);
            var weights = await _db.WeightLogs.AsNoTracking()
                .Where(w => w.UserId == userId && w.LoggedAt >= utcStart && w.LoggedAt < utcEnd)
                .OrderBy(w => w.LoggedAt)
                .Select(w => new { w.LoggedAt, w.WeightKg }).ToListAsync(ct);

            // ── Build buckets ──────────────────────────────────────────────────
            var buckets = BuildBuckets(localStart, localToday, bucket);
            var consumed = new Dictionary<DateTime, int>();
            var burned = new Dictionary<DateTime, int>();
            var water = new Dictionary<DateTime, int>();
            foreach (var b in buckets) { consumed[b] = 0; burned[b] = 0; water[b] = 0; }

            DateTime Key(DateTime local) => bucket == Bucket.Month
                ? new DateTime(local.Year, local.Month, 1)
                : local.Date;

            foreach (var f in foods)
            {
                var k = Key(LocalDay(f.LoggedAt));
                if (consumed.ContainsKey(k)) consumed[k] += f.Calories;
                if (f.FoodName.Contains("water", StringComparison.OrdinalIgnoreCase) && water.ContainsKey(k)) water[k]++;
            }
            foreach (var r in runs)
            {
                var k = Key(LocalDay(r.RunDate));
                if (burned.ContainsKey(k)) burned[k] += r.Calories;
            }
            foreach (var a in acts)
            {
                var k = Key(LocalDay(a.StartTime));
                if (burned.ContainsKey(k))
                    burned[k] += CalorieBurnCalculator.CaloriesForActivity(a.Type, a.DurationMinutes, user?.WeightKg, user?.Age, user?.Gender);
            }

            var calorieSeries = buckets.Select(b => new CaloriePointDto
            {
                Date = b,
                Label = LabelFor(b, bucket),
                Consumed = consumed[b],
                Burned = burned[b],
            }).ToList();

            var waterTrend = buckets.Select(b => new TrendPointDto
            {
                Date = b, Label = LabelFor(b, bucket), Value = water[b],
            }).ToList();

            var weightTrend = weights.Select(w => new TrendPointDto
            {
                Date = w.LoggedAt, Label = w.LoggedAt.AddMinutes(offset).ToString("MMM d", CultureInfo.InvariantCulture),
                Value = w.WeightKg,
            }).ToList();

            // ── Top activities (minutes by type: runs + activity types) ────────
            var byType = acts.GroupBy(a => a.Type)
                .ToDictionary(g => g.Key, g => (double)g.Sum(x => x.DurationMinutes));
            var runMin = runs.Sum(r => r.DurationMinutes);
            if (runMin > 0) byType["running"] = byType.GetValueOrDefault("running") + runMin;
            var topActivities = byType.OrderByDescending(kv => kv.Value)
                .Take(5)
                .Select(kv => new NamedTotalDto { Name = kv.Key, Value = kv.Value })
                .ToList();

            // ── Most active day (by burned) ────────────────────────────────────
            var mostActive = calorieSeries.OrderByDescending(p => p.Burned).FirstOrDefault();

            return new AnalyticsDto
            {
                Period = period,
                StartDate = localStart,
                EndDate = localToday,
                TotalConsumed = consumed.Values.Sum(),
                TotalBurned = burned.Values.Sum(),
                NetCalories = consumed.Values.Sum() - burned.Values.Sum(),
                TotalStudyMinutes = studies.Sum(s => s.DurationMinutes),
                TotalRunKm = Math.Round(runs.Sum(r => r.DistanceKm), 2),
                WorkoutSessions = runs.Count + acts.Count(a => CalorieBurnCalculator.Met(a.Type) > 0),
                WaterCount = water.Values.Sum(),
                CalorieSeries = calorieSeries,
                WaterTrend = waterTrend,
                WeightTrend = weightTrend,
                TopActivities = topActivities,
                MostActiveDay = mostActive != null && mostActive.Burned > 0
                    ? mostActive.Date.ToString("dddd, MMM d", CultureInfo.InvariantCulture) : null,
                TopActivity = topActivities.FirstOrDefault()?.Name,
                LatestWeightKg = user?.WeightKg,
                WeightChangeKg = weights.Count >= 2
                    ? Math.Round(weights.Last().WeightKg - weights.First().WeightKg, 1) : null,
            };
        }

        private enum Bucket { Day, Month }

        private static List<DateTime> BuildBuckets(DateTime start, DateTime today, Bucket bucket)
        {
            var list = new List<DateTime>();
            if (bucket == Bucket.Month)
            {
                var d = new DateTime(start.Year, start.Month, 1);
                var end = new DateTime(today.Year, today.Month, 1);
                while (d <= end) { list.Add(d); d = d.AddMonths(1); }
            }
            else
            {
                for (var d = start.Date; d <= today.Date; d = d.AddDays(1)) list.Add(d);
            }
            return list;
        }

        private static string LabelFor(DateTime d, Bucket bucket) =>
            bucket == Bucket.Month
                ? d.ToString("MMM", CultureInfo.InvariantCulture)
                : d.ToString("ddd", CultureInfo.InvariantCulture);
    }
}
