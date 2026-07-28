using System.ComponentModel.DataAnnotations;

namespace AIAssistant.BAL.DTOs
{
    public class NotificationDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public string Kind { get; set; } = string.Empty;
        public string? RelatedEntityType { get; set; }
        public int? RelatedEntityId { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ReadAt { get; set; }
    }

    public class DeviceTokenRegisterDto
    {
        [Required, MaxLength(500)]
        public string Token { get; set; } = string.Empty;

        [MaxLength(20)]
        public string Platform { get; set; } = "unknown";

        [MaxLength(200)]
        public string? DeviceName { get; set; }
    }

    public class DeviceTokenUnregisterDto
    {
        [Required]
        public string Token { get; set; } = string.Empty;
    }

    public class PushDiagnosticsDto
    {
        public bool FcmConfiguredOnServer { get; set; }
        public int DeviceTokenCount { get; set; }
        public List<DeviceTokenSummary> Tokens { get; set; } = new();
    }

    public class DeviceTokenSummary
    {
        public string TokenPrefix { get; set; } = string.Empty;   // first 12 chars for safety
        public string Platform { get; set; } = string.Empty;
        public string? DeviceName { get; set; }
        public DateTime LastSeenAt { get; set; }
    }

    public class PushTestResultDto
    {
        public bool FcmConfiguredOnServer { get; set; }
        public int DeviceTokenCount { get; set; }
        public int DeliveredCount { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class NotificationActionDto
    {
        /// <summary>yes | no | done | snooze</summary>
        [Required, MaxLength(20)]
        public string Action { get; set; } = string.Empty;

        /// <summary>Only used when Action == "snooze". Clamped to 5–1440.</summary>
        public int? SnoozeMinutes { get; set; }
    }

    public class NotificationActionResultDto
    {
        public string Message { get; set; } = string.Empty;
    }
}
