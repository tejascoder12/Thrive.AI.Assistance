using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AIAssistant.DAL.Model
{
    public class StudyLog
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(120)]
        public string Subject { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? Topic { get; set; }

        [Required]
        public DateTime SessionStart { get; set; }

        public DateTime? SessionEnd { get; set; }

        public int DurationMinutes { get; set; }

        [Range(0, 10)]
        public int FocusScore { get; set; }

        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }
    }
}
