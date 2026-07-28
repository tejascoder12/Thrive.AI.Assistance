using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Helpers;
using AIAssistant.DAL.Data;
using Microsoft.EntityFrameworkCore;

namespace AIAssistant.BAL.Services
{
    /// <summary>
    /// Computes streaks, achievements and XP/level purely from existing logs — no
    /// extra writes, so it's always consistent. Streaks reward consistency (a day
    /// counts if the user did the thing), and "current" streaks stay alive as long
    /// as today or yesterday is covered (one grace day, so a late log doesn't reset).
    /// </summary>
    public class GamificationService : IGamificationService
    {
        private readonly AppDbContext _db;
        private readonly ClientContext _client;

        public GamificationService(AppDbContext db, ClientContext client)
        {
            _db = db;
            _client = client;
        }

        public async Task<GamificationDto> GetAsync(int userId, CancellationToken ct = default)
        {
            var offset = _client.TimezoneOffsetMinutes
                ?? await _db.Users.Where(u => u.Id == userId).Select(u => (int?)u.TimezoneOffsetMinutes).FirstOrDefaultAsync(ct)
                ?? 0;
            var today = DateTime.UtcNow.AddMinutes(offset).Date;

            // Pull event timestamps once, project to local days.
            var runDates = LocalDays(await _db.RunLogs.Where(r => r.UserId == userId).Select(r => r.RunDate).ToListAsync(ct), offset);
            var actWorkoutDates = LocalDays(await _db.ActivityLogs
                .Where(a => a.UserId == userId && WorkoutTypes.Contains(a.Type))
                .Select(a => a.StartTime).ToListAsync(ct), offset);
            var workoutDates = new HashSet<DateTime>(runDates); workoutDates.UnionWith(actWorkoutDates);

            var foodTimes = await _db.FoodLogs.Where(f => f.UserId == userId)
                .Select(f => new { f.LoggedAt, f.FoodName }).ToListAsync(ct);
            var mealDates = LocalDays(foodTimes.Select(f => f.LoggedAt), offset);
            var waterDates = LocalDays(foodTimes.Where(f => f.FoodName.ToLower().Contains("water")).Select(f => f.LoggedAt), offset);
            var studyDates = LocalDays(await _db.StudyLogs.Where(s => s.UserId == userId).Select(s => s.SessionStart).ToListAsync(ct), offset);

            var overall = new HashSet<DateTime>(workoutDates);
            overall.UnionWith(mealDates); overall.UnionWith(studyDates);

            var streaks = new List<StreakDto>
            {
                Streak("overall", "Daily streak", overall, today),
                Streak("workout", "Workout streak", workoutDates, today),
                Streak("water", "Hydration streak", waterDates, today),
                Streak("meal", "Meal-logging streak", mealDates, today),
                Streak("study", "Study streak", studyDates, today),
            };

            // Aggregates for achievements.
            var totalRunKm = await _db.RunLogs.Where(r => r.UserId == userId).SumAsync(r => (double?)r.DistanceKm, ct) ?? 0;
            var totalStudyMin = await _db.StudyLogs.Where(s => s.UserId == userId).SumAsync(s => (int?)s.DurationMinutes, ct) ?? 0;
            var totalFoods = foodTimes.Count;
            var totalRuns = runDates.Count == 0 ? await _db.RunLogs.CountAsync(r => r.UserId == userId, ct) : await _db.RunLogs.CountAsync(r => r.UserId == userId, ct);
            var overallLongest = streaks[0].Longest;

            var achievements = BuildAchievements(totalRunKm, totalStudyMin, totalFoods, totalRuns, overallLongest,
                streaks[1].Longest, streaks[2].Longest);

            // XP: rewards volume + consistency. Level curve: 100 XP per level (rising).
            var xp = (int)(totalRunKm * 10) + totalStudyMin / 5 + totalFoods * 3
                     + overall.Count * 5 + achievements.Count(a => a.Unlocked) * 50;
            var (level, into, forNext) = Level(xp);

            return new GamificationDto
            {
                Level = level,
                Xp = xp,
                XpIntoLevel = into,
                XpForNextLevel = forNext,
                Streaks = streaks,
                Achievements = achievements,
                UnlockedCount = achievements.Count(a => a.Unlocked),
            };
        }

        // ── streak math ──────────────────────────────────────────────────────
        private static StreakDto Streak(string kind, string label, HashSet<DateTime> days, DateTime today)
        {
            var activeToday = days.Contains(today);
            return new StreakDto
            {
                Kind = kind,
                Label = label,
                Current = CurrentStreak(days, today),
                Longest = LongestStreak(days),
                ActiveToday = activeToday,
            };
        }

        private static int CurrentStreak(HashSet<DateTime> days, DateTime today)
        {
            if (days.Count == 0) return 0;
            // Anchor on today if present, else yesterday (one grace day).
            var anchor = days.Contains(today) ? today
                       : days.Contains(today.AddDays(-1)) ? today.AddDays(-1)
                       : (DateTime?)null;
            if (anchor is null) return 0;
            var n = 0; var d = anchor.Value;
            while (days.Contains(d)) { n++; d = d.AddDays(-1); }
            return n;
        }

        private static int LongestStreak(HashSet<DateTime> days)
        {
            if (days.Count == 0) return 0;
            var sorted = days.OrderBy(x => x).ToList();
            int best = 1, run = 1;
            for (var i = 1; i < sorted.Count; i++)
            {
                run = sorted[i] == sorted[i - 1].AddDays(1) ? run + 1 : 1;
                best = Math.Max(best, run);
            }
            return best;
        }

        // ── achievements ─────────────────────────────────────────────────────
        private static List<AchievementDto> BuildAchievements(
            double totalRunKm, int totalStudyMin, int totalFoods, int totalRuns,
            int overallLongest, int workoutLongest, int waterLongest)
        {
            AchievementDto A(string code, string title, string desc, string icon, double value, double target) => new()
            {
                Code = code, Title = title, Description = desc, Icon = icon,
                Unlocked = value >= target,
                Progress = (int)Math.Clamp(value / target * 100, 0, 100),
            };

            return new List<AchievementDto>
            {
                A("first_run", "First Steps", "Log your first run", "🏃", totalRuns, 1),
                A("run_10km", "10K Club", "Run 10 km in total", "🥉", totalRunKm, 10),
                A("run_50km", "Half-Century", "Run 50 km in total", "🥈", totalRunKm, 50),
                A("run_100km", "Century Runner", "Run 100 km in total", "🥇", totalRunKm, 100),
                A("study_10h", "Focused Mind", "Study 10 hours in total", "📚", totalStudyMin, 600),
                A("study_50h", "Scholar", "Study 50 hours in total", "🎓", totalStudyMin, 3000),
                A("meals_50", "Food Tracker", "Log 50 meals", "🍽️", totalFoods, 50),
                A("streak_7", "One Week Strong", "7-day activity streak", "🔥", overallLongest, 7),
                A("streak_30", "Unstoppable", "30-day activity streak", "⚡", overallLongest, 30),
                A("workout_7", "Consistent Athlete", "7-day workout streak", "💪", workoutLongest, 7),
                A("hydration_7", "Well Hydrated", "7-day hydration streak", "💧", waterLongest, 7),
            };
        }

        // ── XP / level ───────────────────────────────────────────────────────
        // Level n requires 100*n cumulative XP within the level band (rising cost).
        private static (int level, int into, int forNext) Level(int xp)
        {
            int level = 1, need = 100, acc = 0;
            while (xp >= acc + need) { acc += need; level++; need = 100 * level; }
            return (level, xp - acc, need);
        }

        private static readonly HashSet<string> WorkoutTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "run", "running", "jog", "jogging", "walk", "walking", "gym", "weights",
            "workout", "cycle", "cycling", "bike", "swim", "swimming", "yoga", "hiit",
            "dance", "dancing", "football", "soccer", "cricket", "basketball", "tennis",
            "badminton", "trek", "trekking", "hike", "hiking", "climb", "climbing", "skip", "skipping",
        };

        private static HashSet<DateTime> LocalDays(IEnumerable<DateTime> utc, int offset) =>
            new(utc.Select(t => DateTime.SpecifyKind(t, DateTimeKind.Unspecified).AddMinutes(offset).Date));
    }
}
