using AIAssistant.BAL.Services.Nudges;
using AIAssistant.DAL.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AIAssistant.BAL.BackgroundJobs
{
    /// <summary>
    /// Every <see cref="PollInterval"/>, walks active users and asks
    /// SmartNudgeService whether any of the 6 rules want to fire right now.
    /// "Active" = user has at least one log of any kind in the last 14 days,
    /// to avoid pinging dormant accounts.
    /// </summary>
    public class SmartNudgeHostedService : BackgroundService
    {
        public static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan ActiveWindow = TimeSpan.FromDays(14);

        private readonly IServiceProvider _sp;
        private readonly ILogger<SmartNudgeHostedService> _log;

        public SmartNudgeHostedService(IServiceProvider sp, ILogger<SmartNudgeHostedService> log)
        {
            _sp = sp;
            _log = log;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _log.LogInformation("SmartNudgeHostedService started; polling every {Min} min", (int)PollInterval.TotalMinutes);
            // Stagger first run so multiple background services don't all hit the DB on boot.
            try { await Task.Delay(TimeSpan.FromSeconds(45), stoppingToken); }
            catch (OperationCanceledException) { return; }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await TickAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _log.LogError(ex, "Smart-nudge tick failed");
                }
                try { await Task.Delay(PollInterval, stoppingToken); }
                catch (OperationCanceledException) { break; }
            }
        }

        private async Task TickAsync(CancellationToken ct)
        {
            using var scope = _sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var nudges = scope.ServiceProvider.GetRequiredService<SmartNudgeService>();

            var cutoff = DateTime.UtcNow - ActiveWindow;

            // A user is "active" if they have any recent log signal — keeps the
            // scheduler O(active users) instead of O(all users).
            var activeUserIds = await db.Users
                .Where(u =>
                    db.RunLogs.Any(r => r.UserId == u.Id && r.RunDate >= cutoff) ||
                    db.StudyLogs.Any(s => s.UserId == u.Id && s.SessionStart >= cutoff) ||
                    db.SleepLogs.Any(s => s.UserId == u.Id && s.SleepTime >= cutoff) ||
                    db.FoodLogs.Any(f => f.UserId == u.Id && f.LoggedAt >= cutoff) ||
                    db.ActivityLogs.Any(a => a.UserId == u.Id && a.StartTime >= cutoff))
                .Select(u => u.Id)
                .ToListAsync(ct);

            var totalFired = 0;
            foreach (var uid in activeUserIds)
            {
                if (ct.IsCancellationRequested) break;
                try
                {
                    totalFired += await nudges.EvaluateUserAsync(uid, ct);
                }
                catch (Exception ex)
                {
                    _log.LogWarning(ex, "Smart-nudge evaluation failed for user {UserId}", uid);
                }
            }

            if (totalFired > 0)
                _log.LogInformation("Smart-nudge tick: evaluated {N} users, fired {F} nudge(s).", activeUserIds.Count, totalFired);
        }
    }
}
