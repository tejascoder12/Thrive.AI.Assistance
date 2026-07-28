using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AIAssistant.DAL.Model
{
    public class SleepLog
    {
        [Key]
        public int Id { get; set; }

        public DateTime SleepTime { get; set; }
        public DateTime WakeTime { get; set; }
        public int DurationMinutes { get; set; }

        [Range(0, 10)]
        public int QualityScore { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }
    }
}
