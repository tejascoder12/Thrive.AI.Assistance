using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AIAssistant.DAL.Model
{
    public class DeviceToken
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(500)]
        public string Token { get; set; } = string.Empty;

        [MaxLength(20)]
        public string Platform { get; set; } = "unknown"; // android | ios | web | windows

        [MaxLength(200)]
        public string? DeviceName { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime LastSeenAt { get; set; } = DateTime.UtcNow;
        public DateTime? RevokedAt { get; set; }

        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }
    }
}
