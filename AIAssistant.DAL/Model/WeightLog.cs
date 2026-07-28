using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AIAssistant.DAL.Model
{
    /// <summary>A point in the user's weight history — powers the weight-trend chart.</summary>
    public class WeightLog
    {
        [Key]
        public int Id { get; set; }

        public double WeightKg { get; set; }

        public DateTime LoggedAt { get; set; } = DateTime.UtcNow;

        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }
    }
}
