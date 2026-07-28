using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AIAssistant.DAL.Model
{
    /// <summary>
    /// An AI-generated personalized daily routine. The structured items are
    /// materialized into Reminders each day so the user gets notified through
    /// the day (run, meals, study, water, sleep, ...). One active routine per user.
    /// </summary>
    public class DailyRoutine
    {
        [Key]
        public int Id { get; set; }

        /// <summary>What the routine is for, e.g. "burn fat, gain muscle".</summary>
        [MaxLength(300)]
        public string Goal { get; set; } = string.Empty;

        /// <summary>JSON array of { time:"HH:mm", title, category, description }.</summary>
        [Required]
        public string ItemsJson { get; set; } = "[]";

        public bool IsActive { get; set; } = true;

        /// <summary>Last user-local date (UTC-midnight kind) we created reminders for.</summary>
        public DateTime? LastMaterializedDate { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }
    }
}
