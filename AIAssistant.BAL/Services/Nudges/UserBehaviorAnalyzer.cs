using AIAssistant.DAL.Data;
using Microsoft.EntityFrameworkCore;

namespace AIAssistant.BAL.Services.Nudges
{
    /// <summary>
    /// Derives a user's *peak hours* (when they usually run / study) and *quiet
    /// hours* (when they're typically asleep) from existing logs. The smart-nudge
    /// scheduler uses these so a night-owl student doesn't get "go for a run!"
    /// pings at 6 AM.
    /// </summary>
    public class UserBehaviorAnalyzer
    {
        // Cold-start defaults when the user has too little data.
        public const int DefaultRunHour = 7;        // morning jog
        public const int DefaultStudyHour = 19;     // 7pm
        public const int DefaultQuietStartHour = 23; // 11pm
        public const int DefaultQuietEndHour = 7;    // 7am

        // Need at least this many samples in the window before trusting the pattern.
        private const int MinRunsForPeak = 3;
        private const int MinStudyForPeak = 5;
        private const int MinSleepsForQuiet = 3;

        private readonly AppDbContext _db;
        public UserBehaviorAnalyzer(AppDbContext db) { _db = db; }

        public async Task<UserBehavior> AnalyzeAsync(int userId, CancellationToken ct = default)
        {
            var since = DateTime.UtcNow.AddDays(-21);

            var runs = await _db.RunLogs.AsNoTracking()
                .Where(r => r.UserId == userId && r.RunDate >= since)
                .Select(r => r.RunDate)
                .ToListAsync(ct);

            var studies = await _db.StudyLogs.AsNoTracking()
                .Where(s => s.UserId == userId && s.SessionStart >= since)
                .Select(s => s.SessionStart)
                .ToListAsync(ct);

            var sleeps = await _db.SleepLogs.AsNoTracking()
                .Where(s => s.UserId == userId && s.SleepTime >= since)
                .Select(s => new { s.SleepTime, s.WakeTime, s.DurationMinutes })
                .ToListAsync(ct);

            int? peakRun = runs.Count >= MinRunsForPeak
                ? ModeHour(runs)
                : null;

            int? peakStudy = studies.Count >= MinStudyForPeak
                ? ModeHour(studies)
                : null;

            int quietStart = DefaultQuietStartHour;
            int quietEnd = DefaultQuietEndHour;
            int avgSleepMinutesLast3 = 0;
            int? typicalBedHour = null;

            if (sleeps.Count >= MinSleepsForQuiet)
            {
                // Bedtime in UTC hour. Median is more robust than mean against the
                // occasional Netflix-binge-till-3am outlier.
                var bedHours = sleeps.Select(s => s.SleepTime.Hour).OrderBy(h => h).ToList();
                var wakeHours = sleeps.Select(s => s.WakeTime.Hour).OrderBy(h => h).ToList();
                quietStart = bedHours[bedHours.Count / 2];
                quietEnd = wakeHours[wakeHours.Count / 2];
                typicalBedHour = quietStart;

                var last3 = sleeps
                    .OrderByDescending(s => s.WakeTime)
                    .Take(3)
                    .ToList();
                avgSleepMinutesLast3 = last3.Count == 0 ? 0 : (int)last3.Average(s => s.DurationMinutes);
            }

            return new UserBehavior
            {
                UserId = userId,
                PeakRunHourUtc = peakRun,
                PeakStudyHourUtc = peakStudy,
                QuietStartHourUtc = quietStart,
                QuietEndHourUtc = quietEnd,
                TypicalBedHourUtc = typicalBedHour,
                AverageSleepMinutesLast3Days = avgSleepMinutesLast3,
                HasSufficientRunData = runs.Count >= MinRunsForPeak,
                HasSufficientStudyData = studies.Count >= MinStudyForPeak,
                HasSufficientSleepData = sleeps.Count >= MinSleepsForQuiet,
                RunCountInWindow = runs.Count,
                StudyCountInWindow = studies.Count,
            };
        }

        /// <summary>Returns true when <paramref name="nowUtc"/> falls inside the user's quiet window.</summary>
        public static bool IsQuietHour(UserBehavior b, DateTime nowUtc)
        {
            var h = nowUtc.Hour;
            if (b.QuietStartHourUtc < b.QuietEndHourUtc)
                return h >= b.QuietStartHourUtc && h < b.QuietEndHourUtc;
            // Window wraps midnight, e.g. 23 → 7.
            return h >= b.QuietStartHourUtc || h < b.QuietEndHourUtc;
        }

        private static int ModeHour(IEnumerable<DateTime> times) =>
            times.GroupBy(t => t.Hour)
                 .OrderByDescending(g => g.Count())
                 .ThenBy(g => g.Key)
                 .First().Key;
    }

    public class UserBehavior
    {
        public int UserId { get; set; }

        public int? PeakRunHourUtc { get; set; }       // null when <3 runs in 21 days
        public int? PeakStudyHourUtc { get; set; }     // null when <5 sessions in 21 days
        public int QuietStartHourUtc { get; set; }
        public int QuietEndHourUtc { get; set; }
        public int? TypicalBedHourUtc { get; set; }
        public int AverageSleepMinutesLast3Days { get; set; }

        public bool HasSufficientRunData { get; set; }
        public bool HasSufficientStudyData { get; set; }
        public bool HasSufficientSleepData { get; set; }
        public int RunCountInWindow { get; set; }
        public int StudyCountInWindow { get; set; }
    }
}
