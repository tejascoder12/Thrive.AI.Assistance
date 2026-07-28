using System.ComponentModel.DataAnnotations;

namespace AIAssistant.DAL.Model
{
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(120)]
        public string Email { get; set; } = string.Empty;

        [Required, MaxLength(120)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>"user" | "admin" — gates admin-only endpoints (e.g. food DB editing).</summary>
        [MaxLength(20)]
        public string Role { get; set; } = "user";

        /// <summary>
        /// User's local-time offset from UTC in minutes (east positive; IST = +330).
        /// Kept fresh from the X-Timezone-Offset header on every API call so
        /// background jobs (nudges, weekly reports) can schedule in local time.
        /// </summary>
        public int TimezoneOffsetMinutes { get; set; } = 0;

        // ── Body metrics — used for scientifically-based MET calorie-burn math.
        //    Null until the user sets a profile; calculations fall back to safe
        //    population defaults when missing.
        public double? WeightKg { get; set; }
        public double? HeightCm { get; set; }
        public int? Age { get; set; }
        /// <summary>"male" | "female" | "other" (nullable).</summary>
        [MaxLength(10)]
        public string? Gender { get; set; }

        public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
        public ICollection<ActivityLog> ActivityLogs { get; set; } = new List<ActivityLog>();
        public ICollection<StudyLog> StudyLogs { get; set; } = new List<StudyLog>();
        public ICollection<SleepLog> SleepLogs { get; set; } = new List<SleepLog>();
        public ICollection<RunLog> RunLogs { get; set; } = new List<RunLog>();
        public ICollection<FoodLog> FoodLogs { get; set; } = new List<FoodLog>();
        public ICollection<Reminder> Reminders { get; set; } = new List<Reminder>();
        public ICollection<AIRecommendation> AIRecommendations { get; set; } = new List<AIRecommendation>();
        public ICollection<DailySummary> DailySummaries { get; set; } = new List<DailySummary>();
        public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
        public ICollection<DeviceToken> DeviceTokens { get; set; } = new List<DeviceToken>();
        public ICollection<AssistantMessage> AssistantMessages { get; set; } = new List<AssistantMessage>();
    }
}
