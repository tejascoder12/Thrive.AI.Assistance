using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AIAssistant.DAL.Model
{
    public class RunLog
    {
        [Key]
        public int Id { get; set; }

        public double DistanceKm { get; set; }
        public int DurationMinutes { get; set; }
        public int Calories { get; set; }
        public int Steps { get; set; }
        public DateTime RunDate { get; set; } = DateTime.UtcNow;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }
    }
}
