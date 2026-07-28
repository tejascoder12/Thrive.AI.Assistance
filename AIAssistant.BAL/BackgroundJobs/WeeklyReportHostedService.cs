using AIAssistant.BAL.Services;
using AIAssistant.DAL.Data;
using AIAssistant.DAL.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AIAssistant.BAL.BackgroundJobs
{
    /// <summary>
    /// Two responsibilities, both keyed to the user's local timezone:
    ///   1. Sunday evening (local ≥ 19:00): generate the weekly AI report once per
    ///      week and push a "report ready" notification.
    ///   2. Daily (local ≥ 01:00): upsert yesterday's DailySummary row so weekly
    ///      aggregation and dashboards have precomputed per-day scores.
    /// The unique DB indexes make both operations idempotent across ticks/restarts.
    /// </summary>
    public class WeeklyReportHostedService : BackgroundService
    {
        public static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(30);
        private static readonly TimeSpan ActiveWindow = TimeSpan.FromDays(14);

        private readonly IServiceProvider _sp;
        private readonly ILogger<WeeklyReportHostedService> _log;

        public WeeklyReportHostedService(IServiceProvider sp, ILogger<WeeklyReportHostedService> log)
        {
            _sp = sp;
            _log = log;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _log.LogInformation("WeeklyReportHostedService started; polling every {Min} min", (int)PollInterval.TotalMinutes);
            // Stagger first run so background services don't all hit the DB on boot.
            try { await Task.Delay(TimeSpan.FromSeconds(90), stoppingToken); }
            catch (OperationCanceledException) { return; }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await TickAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _log.LogError(ex, "Weekly-report tick failed");
                }
                try { await Task.Delay(PollInterval, stoppingToken); }
                catch (OperationCanceledException) { break; }
            }
        }

        private async Task TickAsync(CancellationToken ct)
        {
            using var scope = _sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            // Re-create today's reminders for every active AI daily routine.
            try
            {
                await scope.ServiceProvider.GetRequiredService<IRoutineService>()
                    .MaterializeDueRoutinesAsync(ct);
            }
            catch (Exception ex)
            {
                _log.LogWarning(ex, "Routine materialization failed");
            }

            var cutoff = DateTime.UtcNow - ActiveWindow;
            var activeUsers = await db.Users
                .Where(u =>
                    db.RunLogs.Any(r => r.UserId == u.Id && r.RunDate >= cutoff) ||
                    db.StudyLogs.Any(s => s.UserId == u.Id && s.SessionStart >= cutoff) ||
                    db.SleepLogs.Any(s => s.UserId == u.Id && s.SleepTime >= cutoff) ||
                    db.FoodLogs.Any(f => f.UserId == u.Id && f.LoggedAt >= cutoff) ||
                    db.ActivityLogs.Any(a => a.UserId == u.Id && a.StartTime >= cutoff))
                .Select(u => new { u.Id, u.TimezoneOffsetMinutes })
                .ToListAsync(ct);

            foreach (var user in activeUsers)
            {
                if (ct.IsCancellationRequested) break;
                try
                {
                    await EnsureDailySummaryAsync(scope.ServiceProvider, user.Id, user.TimezoneOffsetMinutes, ct);
                    await MaybeGenerateWeeklyReportAsync(scope.ServiceProvider, user.Id, user.TimezoneOffsetMinutes, ct);
                }
                catch (Exception ex)
                {
                    _log.LogWarning(ex, "Weekly-report processing failed for user {UserId}", user.Id);
                }
            }
        }

        private async Task MaybeGenerateWeeklyReportAsync(IServiceProvider sp, int userId, int offset, CancellationToken ct)
        {
            var localNow = DateTime.UtcNow.AddMinutes(offset);
            if (localNow.DayOfWeek != DayOfWeek.Sunday || localNow.Hour < 19) return;

            var reports = sp.GetRequiredService<IWeeklyReportService>();
            if (await reports.ExistsForCurrentWeekAsync(userId, ct)) return;

            var report = await reports.GenerateAsync(userId, force: false, ct);

            var notifications = sp.GetRequiredService<INotificationService>();
            await notifications.CreateAndPushAsync(
                userId,
                "Your weekly report is ready 📊",
                "See how your week went and get 3-5 tips for next week.",
                kind: "weekly_report",
                relatedType: "WeeklyReport",
                relatedId: report.Id,
                ct: ct,
                extraData: new Dictionary<string, string> { ["route"] = "/reports/weekly" });

            _log.LogInformation("Weekly report generated + pushed for user {UserId} (week {Week:yyyy-MM-dd})",
                userId, report.WeekStartDate);
        }

        private async Task EnsureDailySummaryAsync(IServiceProvider sp, int userId, int offset, CancellationToken ct)
        {
            var localNow = DateTime.UtcNow.AddMinutes(offset);
            if (localNow.Hour < 1) return; // give the day a moment to actually end

            var yesterdayLocal = DateTime.SpecifyKind(localNow.Date.AddDays(-1), DateTimeKind.Utc);

            var db = sp.GetRequiredService<AppDbContext>();
            var exists = await db.DailySummaries.AnyAsync(
                d => d.UserId == userId && d.Date == yesterdayLocal, ct);
            if (exists) return;

            // Query window for the local day expressed in UTC.
            var utcStart = yesterdayLocal.AddMinutes(-offset);
            var utcEnd = utcStart.AddDays(1);

            var studyMinutes = await db.StudyLogs
                .Where(s => s.UserId == userId && s.SessionStart >= utcStart && s.SessionStart < utcEnd)
                .SumAsync(s => (int?)s.DurationMinutes, ct) ?? 0;
            var sleepMinutes = await db.SleepLogs
                .Where(s => s.UserId == userId && s.WakeTime >= utcStart && s.WakeTime < utcEnd)
                .SumAsync(s => (int?)s.DurationMinutes, ct) ?? 0;
            var runMinutes = await db.RunLogs
                .Where(r => r.UserId == userId && r.RunDate >= utcStart && r.RunDate < utcEnd)
                .SumAsync(r => (int?)r.DurationMinutes, ct) ?? 0;
            var junkCount = await db.FoodLogs
                .CountAsync(f => f.UserId == userId && f.IsJunk && f.LoggedAt >= utcStart && f.LoggedAt < utcEnd, ct);

            var activity = sp.GetRequiredService<IActivityService>();
            var score = await activity.GetProductivityScoreAsync(userId, utcStart);

            db.DailySummaries.Add(new DailySummary
            {
                UserId = userId,
                Date = yesterdayLocal,
                StudyMinutes = studyMinutes,
                SleepMinutes = sleepMinutes,
                RunMinutes = runMinutes,
                JunkFoodCount = junkCount,
                ProductivityScore = score.Score,
            });

            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                // Unique (UserId, Date) index hit by a concurrent tick — fine, it exists.
                db.ChangeTracker.Clear();
            }
        }
    }
}
