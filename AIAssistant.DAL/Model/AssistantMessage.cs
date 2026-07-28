using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AIAssistant.DAL.Model
{
    /// <summary>
    /// One turn of the AI assistant conversation. Used both for the user's
    /// chat history and (eventually) as context the model can read on future
    /// turns to deliver personalised predictions/suggestions.
    /// </summary>
    public class AssistantMessage
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(20)]
        public string Role { get; set; } = "user"; // "user" | "assistant"

        [Required]
        public string Content { get; set; } = string.Empty;

        // Populated for assistant turns: the LLM's classified intent.
        [MaxLength(40)]
        public string? Intent { get; set; }

        // If the dispatch saved something, link to it for retrieval later.
        [MaxLength(40)]
        public string? SavedEntityType { get; set; }
        public int? SavedEntityId { get; set; }

        [MaxLength(40)]
        public string? Provider { get; set; } // ollama | groq

        [MaxLength(80)]
        public string? Model { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }
    }
}
