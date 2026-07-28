using AIAssistant.BAL.DTOs;
using AIAssistant.DAL.Model;

namespace AIAssistant.BAL.Services
{
    public interface INotificationService
    {
        Task<List<NotificationDto>> GetAllAsync(int userId, bool unreadOnly = false);
        Task<int> GetUnreadCountAsync(int userId);
        Task MarkReadAsync(int userId, int id);
        Task MarkAllReadAsync(int userId);
        Task DeleteAsync(int userId, int id);

        // Internal: create and (optionally) push via FCM.
        // <paramref name="extraData"/> is merged into the FCM data payload (keys
        // like nudgeKind, prefillText, actionLabel for smart nudges with action
        // buttons). Pass null for plain reminders.
        Task<Notification> CreateAndPushAsync(int userId, string title, string body,
            string kind = "info", string? relatedType = null, int? relatedId = null,
            CancellationToken ct = default,
            IDictionary<string, string>? extraData = null);

        // Device token management
        Task RegisterDeviceTokenAsync(int userId, DeviceTokenRegisterDto dto);
        Task UnregisterDeviceTokenAsync(int userId, string token);

        // Diagnostics — answers "why aren't my pushes arriving?"
        Task<PushDiagnosticsDto> GetDiagnosticsAsync(int userId, CancellationToken ct = default);
        Task<PushTestResultDto> SendTestPushAsync(int userId, CancellationToken ct = default);
    }
}
