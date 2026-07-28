using System.ComponentModel.DataAnnotations;

namespace AIAssistant.BAL.DTOs
{
    public class ReminderCreateDto
    {
        [Required, MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        [Required]
        public DateTime RemindAt { get; set; }

        [MaxLength(40)]
        public string Category { get; set; } = "general";
    }

    public class ReminderUpdateDto
    {
        [MaxLength(200)]
        public string? Title { get; set; }
        public string? Description { get; set; }
        public DateTime? RemindAt { get; set; }

        [MaxLength(40)]
        public string? Category { get; set; }

        public bool? IsCompleted { get; set; }
    }

    public class ReminderResponseDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime RemindAt { get; set; }
        public string Category { get; set; } = string.Empty;
        public bool IsCompleted { get; set; }
        public bool IsTriggered { get; set; }
        public DateTime? TriggeredAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
