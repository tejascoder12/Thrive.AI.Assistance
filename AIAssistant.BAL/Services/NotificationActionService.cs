using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Helpers;
using AIAssistant.BAL.Services.Nudges;
using AIAssistant.DAL.Data;
using AIAssistant.DAL.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AIAssistant.BAL.Services
{
    public interface INotificationActionService
    {
        /// <summary>
        /// Handles a reply made directly from a push notification
        /// (yes / no / done / snooze). Returns a short human confirmation.
        /// </summary>
        Task<NotificationActionResultDto> HandleAsync(int userId, int notificationId, NotificationActionDto dto, CancellationToken ct = default);
    }

    /// <summary>
    /// Reacts to notification action-button replies:
    ///  - reminder + done/yes  → mark the reminder complete
    ///  - reminder + snooze    → push RemindAt forward; the 30s trigger job re-fires it
    ///  - nudge + yes/no       → feeds the dismiss-streak ledger
    ///  - nudge + snooze       → creates a one-off reminder mirroring the nudge
    /// </summary>
    public class NotificationActionService : INotificationActionService
    {
        private readonly AppDbContext _db;
        private readonly SmartNudgeService _nudges;
        private readonly ILogger<NotificationActionService> _log;

        public NotificationActionService(AppDbContext db, SmartNudgeService nudges, ILogger<NotificationActionService> log)
        {
            _db = db;
            _nudges = nudges;
            _log = log;
        }

        public async Task<NotificationActionResultDto> HandleAsync(int userId, int notificationId, NotificationActionDto dto, CancellationToken ct = default)
        {
            var notification = await _db.Notifications.FirstOrDefaultAsync(
                n => n.Id == notificationId && n.UserId == userId, ct)
                ?? throw new ServiceException(Messages.Notification.NotFound, 404);

            var action = dto.Action.Trim().ToLowerInvariant();
            var snoozeMinutes = Math.Clamp(dto.SnoozeMinutes ?? 30, 5, 1440);
            string message;

            if (notification.Kind == "reminder" &&
                notification.RelatedEntityType == "Reminder" &&
                notification.RelatedEntityId.HasValue)
            {
                var reminder = await _db.Reminders.FirstOrDefaultAsync(
                    r => r.Id == notification.RelatedEntityId.Value && r.UserId == userId, ct);

                switch (action)
                {
                    case "done":
                    case "yes":
                        if (reminder != null) reminder.IsCompleted = true;
                        message = reminder != null ? $"Marked '{reminder.Title}' complete." : "Reminder already gone.";
                        break;

                    case "snooze":
                        if (reminder != null)
                        {
                            reminder.RemindAt = DateTime.UtcNow.AddMinutes(snoozeMinutes);
                            reminder.IsTriggered = false;
                            reminder.TriggeredAt = null;
                            message = $"Snoozed '{reminder.Title}' for {FormatSnooze(snoozeMinutes)}.";
                        }
                        else
                        {
                            message = "Reminder already gone.";
                        }
                        break;

                    case "no":
                        message = "Okay, leaving it as is.";
                        break;

                    default:
                        throw new ServiceException(Messages.Common.InvalidInput);
                }
            }
            else if (notification.Kind == "nudge")
            {
                var nudgeKind = notification.RelatedEntityType ?? "unknown";
                switch (action)
                {
                    case "yes":
                    case "done":
                        await _nudges.RecordResponseAsync(userId, nudgeKind, "tapped", ct);
                        message = "Nice! Open the app to log it in one tap.";
                        break;

                    case "no":
                        await _nudges.RecordResponseAsync(userId, nudgeKind, "dismissed", ct);
                        message = "Got it — I'll ease off this one.";
                        break;

                    case "snooze":
                        // Come back as a normal reminder so the existing trigger
                        // machinery re-delivers it.
                        _db.Reminders.Add(new Reminder
                        {
                            UserId = userId,
                            Title = notification.Title,
                            Description = notification.Body,
                            RemindAt = DateTime.UtcNow.AddMinutes(snoozeMinutes),
                            Category = "nudge",
                        });
                        message = $"I'll remind you again in {FormatSnooze(snoozeMinutes)}.";
                        break;

                    default:
                        throw new ServiceException(Messages.Common.InvalidInput);
                }
            }
            else
            {
                // Generic notifications (weekly_report, info, ...) — just acknowledge.
                message = "Noted.";
            }

            if (!notification.IsRead)
            {
                notification.IsRead = true;
                notification.ReadAt = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync(ct);
            _log.LogInformation("Notification action: user={UserId} id={Id} kind={Kind} action={Action}",
                userId, notificationId, notification.Kind, action);

            return new NotificationActionResultDto { Message = message };
        }

        private static string FormatSnooze(int minutes) =>
            minutes >= 60 && minutes % 60 == 0
                ? $"{minutes / 60} hour{(minutes == 60 ? "" : "s")}"
                : $"{minutes} minutes";
    }
}
