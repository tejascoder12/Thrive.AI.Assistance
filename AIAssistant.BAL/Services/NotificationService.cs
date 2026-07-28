using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Helpers;
using AIAssistant.BAL.Services.Push;
using AIAssistant.DAL.Data;
using AIAssistant.DAL.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AIAssistant.BAL.Services
{
    public class NotificationService : INotificationService
    {
        private readonly AppDbContext _db;
        private readonly IFcmService _fcm;
        private readonly ILogger<NotificationService> _log;

        public NotificationService(AppDbContext db, IFcmService fcm, ILogger<NotificationService> log)
        {
            _db = db;
            _fcm = fcm;
            _log = log;
        }

        public async Task<List<NotificationDto>> GetAllAsync(int userId, bool unreadOnly = false)
        {
            var q = _db.Notifications.AsNoTracking().Where(n => n.UserId == userId);
            if (unreadOnly) q = q.Where(n => !n.IsRead);
            var list = await q.OrderByDescending(n => n.CreatedAt).Take(100).ToListAsync();
            return list.Select(Map).ToList();
        }

        public Task<int> GetUnreadCountAsync(int userId)
            => _db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);

        public async Task MarkReadAsync(int userId, int id)
        {
            var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId)
                ?? throw new ServiceException(Messages.Notification.NotFound, 404);
            if (!n.IsRead)
            {
                n.IsRead = true;
                n.ReadAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
            }
        }

        public async Task MarkAllReadAsync(int userId)
        {
            var unread = await _db.Notifications.Where(n => n.UserId == userId && !n.IsRead).ToListAsync();
            var now = DateTime.UtcNow;
            foreach (var n in unread) { n.IsRead = true; n.ReadAt = now; }
            await _db.SaveChangesAsync();
        }

        public async Task DeleteAsync(int userId, int id)
        {
            var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId)
                ?? throw new ServiceException(Messages.Notification.NotFound, 404);
            _db.Notifications.Remove(n);
            await _db.SaveChangesAsync();
        }

        public async Task<Notification> CreateAndPushAsync(
            int userId, string title, string body, string kind = "info",
            string? relatedType = null, int? relatedId = null,
            CancellationToken ct = default,
            IDictionary<string, string>? extraData = null)
        {
            var entity = new Notification
            {
                UserId = userId,
                Title = title,
                Body = body,
                Kind = kind,
                RelatedEntityType = relatedType,
                RelatedEntityId = relatedId,
            };
            _db.Notifications.Add(entity);
            await _db.SaveChangesAsync(ct);

            try
            {
                var tokens = await _db.DeviceTokens
                    .Where(t => t.UserId == userId && t.RevokedAt == null)
                    .Select(t => t.Token)
                    .ToListAsync(ct);

                if (tokens.Count > 0 && _fcm.IsConfigured)
                {
                    var data = new Dictionary<string, string>
                    {
                        ["kind"] = kind,
                        ["notificationId"] = entity.Id.ToString(),
                        ["title"] = title,    // duplicated so data-only delivery still has it
                        ["body"] = body,
                    };
                    if (relatedType != null) data["relatedType"] = relatedType;
                    if (relatedId.HasValue) data["relatedId"] = relatedId.Value.ToString();
                    if (extraData != null)
                    {
                        foreach (var kv in extraData) data[kv.Key] = kv.Value;
                    }

                    var delivered = await _fcm.SendToTokensAsync(tokens, title, body, data, ct);
                    if (delivered > 0)
                    {
                        entity.IsDelivered = true;
                        await _db.SaveChangesAsync(ct);
                    }
                }
            }
            catch (Exception ex)
            {
                _log.LogWarning(ex, "FCM push failed for user {UserId}", userId);
            }

            return entity;
        }

        public async Task RegisterDeviceTokenAsync(int userId, DeviceTokenRegisterDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Token))
                throw new ServiceException(Messages.Notification.DeviceTokenRequired);

            var existing = await _db.DeviceTokens.FirstOrDefaultAsync(t => t.Token == dto.Token);
            if (existing != null)
            {
                existing.UserId = userId; // reassign if device changed accounts
                existing.LastSeenAt = DateTime.UtcNow;
                existing.RevokedAt = null;
                existing.Platform = dto.Platform;
                existing.DeviceName = dto.DeviceName;
            }
            else
            {
                _db.DeviceTokens.Add(new DeviceToken
                {
                    UserId = userId,
                    Token = dto.Token,
                    Platform = dto.Platform,
                    DeviceName = dto.DeviceName,
                });
            }
            await _db.SaveChangesAsync();
        }

        public async Task UnregisterDeviceTokenAsync(int userId, string token)
        {
            var existing = await _db.DeviceTokens.FirstOrDefaultAsync(
                t => t.UserId == userId && t.Token == token);
            if (existing == null) return;
            existing.RevokedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        public async Task<PushDiagnosticsDto> GetDiagnosticsAsync(int userId, CancellationToken ct = default)
        {
            var tokens = await _db.DeviceTokens
                .Where(t => t.UserId == userId && t.RevokedAt == null)
                .OrderByDescending(t => t.LastSeenAt)
                .ToListAsync(ct);

            return new PushDiagnosticsDto
            {
                FcmConfiguredOnServer = _fcm.IsConfigured,
                DeviceTokenCount = tokens.Count,
                Tokens = tokens.Select(t => new DeviceTokenSummary
                {
                    TokenPrefix = t.Token.Length > 12 ? t.Token[..12] + "..." : t.Token,
                    Platform = t.Platform,
                    DeviceName = t.DeviceName,
                    LastSeenAt = t.LastSeenAt,
                }).ToList(),
            };
        }

        public async Task<PushTestResultDto> SendTestPushAsync(int userId, CancellationToken ct = default)
        {
            var tokens = await _db.DeviceTokens
                .Where(t => t.UserId == userId && t.RevokedAt == null)
                .Select(t => t.Token)
                .ToListAsync(ct);

            var result = new PushTestResultDto
            {
                FcmConfiguredOnServer = _fcm.IsConfigured,
                DeviceTokenCount = tokens.Count,
            };

            if (!_fcm.IsConfigured)
            {
                result.Message = "FCM service account is NOT loaded on the server. " +
                                 "Check fcm-service-account.json is deployed to the app root.";
                return result;
            }
            if (tokens.Count == 0)
            {
                result.Message = "No device tokens registered for this user. " +
                                 "Open the app and confirm the notification permission, " +
                                 "then check that POST /api/notification/device-token was called.";
                return result;
            }

            var delivered = await _fcm.SendToTokensAsync(
                tokens,
                "Test push",
                "If you see this, FCM end-to-end is working.",
                new Dictionary<string, string> { ["kind"] = "test" },
                ct);

            result.DeliveredCount = delivered;
            result.Message = delivered > 0
                ? $"FCM accepted {delivered} of {tokens.Count} token(s)."
                : "FCM rejected every token. They may be expired — uninstall + reinstall the app to refresh.";
            return result;
        }

        private static NotificationDto Map(Notification n) => new()
        {
            Id = n.Id,
            Title = n.Title,
            Body = n.Body,
            Kind = n.Kind,
            RelatedEntityType = n.RelatedEntityType,
            RelatedEntityId = n.RelatedEntityId,
            IsRead = n.IsRead,
            CreatedAt = n.CreatedAt,
            ReadAt = n.ReadAt,
        };
    }
}
