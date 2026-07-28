using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AIAssistant.DAL.Model
{
    public class Notification
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        public string Body { get; set; } = string.Empty;

        [MaxLength(40)]
        public string Kind { get; set; } = "info"; // reminder | ai | system | info

        [MaxLength(40)]
        public string? RelatedEntityType { get; set; } // e.g. "Reminder"
        public int? RelatedEntityId { get; set; }

        public bool IsRead { get; set; }
        public bool IsDelivered { get; set; }   // sent via FCM successfully
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ReadAt { get; set; }

        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }
    }
}
