using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AIAssistant.DAL.Model
{
    public class DailySummary
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public DateTime Date { get; set; }

        public int StudyMinutes { get; set; }
        public int SleepMinutes { get; set; }
        public int RunMinutes { get; set; }
        public int JunkFoodCount { get; set; }
        public int InstagramMinutes { get; set; }

        [Range(0, 100)]
        public int ProductivityScore { get; set; }

        public DateTime CalculatedAt { get; set; } = DateTime.UtcNow;

        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }
    }
}
