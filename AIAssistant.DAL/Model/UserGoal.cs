using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AIAssistant.DAL.Model
{
    /// <summary>
    /// A user-defined target ("study 120 min/day", "run 20 km/week") that the AI
    /// uses to personalise chat replies, nudges and the weekly report.
    /// </summary>
    public class UserGoal
    {
        [Key]
        public int Id { get; set; }

        /// <summary>study | run | sleep | water | food | custom</summary>
        [Required, MaxLength(20)]
        public string Category { get; set; } = "custom";

        public double TargetValue { get; set; }

        /// <summary>minutes | km | hours | glasses | calories</summary>
        [Required, MaxLength(20)]
        public string Unit { get; set; } = "minutes";

        /// <summary>daily | weekly</summary>
        [Required, MaxLength(10)]
        public string Period { get; set; } = "daily";

        [MaxLength(300)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }
    }
}
