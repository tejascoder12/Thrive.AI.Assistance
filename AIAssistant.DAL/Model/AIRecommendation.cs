using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AIAssistant.DAL.Model
{
    public class AIRecommendation
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(40)]
        public string Category { get; set; } = string.Empty; // Health | Study | Productivity | Food

        [Required]
        public string Suggestion { get; set; } = string.Empty;

        [MaxLength(10)]
        public string Priority { get; set; } = "Medium"; // High | Medium | Low

        public bool IsRead { get; set; }
        public bool IsActioned { get; set; }

        public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }
    }
}
