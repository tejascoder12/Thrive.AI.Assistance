using AIAssistant.BAL.Services;
using AIAssistant.DAL.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AIAssistant.BAL.BackgroundJobs
{
    /// <summary>
    /// Every <see cref="PollInterval"/>, finds reminders whose RemindAt has passed and
    /// that haven't been triggered yet. Marks them triggered, creates a Notification row,
    /// and pushes via FCM (best-effort).
    /// </summary>
    public class ReminderTriggerHostedService : BackgroundService
    {
        public static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);

        private readonly IServiceProvider _sp;
        private readonly ILogger<ReminderTriggerHostedService> _log;

        public ReminderTriggerHostedService(IServiceProvider sp, ILogger<ReminderTriggerHostedService> log)
        {
            _sp = sp;
            _log = log;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _log.LogInformation("ReminderTriggerHostedService started; polling every {Sec}s", (int)PollInterval.TotalSeconds);
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await TickAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _log.LogError(ex, "Reminder trigger tick failed");
                }
                try { await Task.Delay(PollInterval, stoppingToken); }
                catch (OperationCanceledException) { break; }
            }
        }

        private async Task TickAsync(CancellationToken ct)
        {
            using var scope = _sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var notifications = scope.ServiceProvider.GetRequiredService<INotificationService>();

            var now = DateTime.UtcNow;
            var due = await db.Reminders
                .Where(r => !r.IsCompleted && !r.IsTriggered && r.RemindAt <= now)
                .OrderBy(r => r.RemindAt)
                .Take(50)
                .ToListAsync(ct);

            if (due.Count == 0) return;

            foreach (var r in due)
            {
                r.IsTriggered = true;
                r.TriggeredAt = now;
            }
            await db.SaveChangesAsync(ct);

            foreach (var r in due)
            {
                try
                {
                    await notifications.CreateAndPushAsync(
                        userId: r.UserId,
                        title: r.Title,
                        body: r.Description ?? "Reminder is due. Want to log progress?",
                        kind: "reminder",
                        relatedType: "Reminder",
                        relatedId: r.Id,
                        ct: ct,
                        extraData: new Dictionary<string, string>
                        {
                            // Reply-from-the-shade buttons: Done / Snooze 10m / Snooze 1h,
                            // handled by POST /api/notification/{id}/action.
                            ["actions"] = "done|snooze:10|snooze:60",
                        });
                }
                catch (Exception ex)
                {
                    _log.LogWarning(ex, "Failed to push notification for reminder {Id}", r.Id);
                }
            }
            _log.LogInformation("Triggered {Count} due reminder(s).", due.Count);
        }
    }
}
