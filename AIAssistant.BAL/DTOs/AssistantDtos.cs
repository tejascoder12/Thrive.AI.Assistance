using System.ComponentModel.DataAnnotations;

namespace AIAssistant.BAL.DTOs
{
    public class AssistantChatDto
    {
        [Required, MaxLength(2000)]
        public string Message { get; set; } = string.Empty;
    }

    public class AssistantResultDto
    {
        public string Intent { get; set; } = string.Empty;   // log_study | log_run | ...
        public string Reply { get; set; } = string.Empty;    // human-readable confirmation
        public string Provider { get; set; } = string.Empty; // ollama | groq | fast-parser
        public string Model { get; set; } = string.Empty;
        public string Source { get; set; } = string.Empty;   // llm | cache | fast-parser
        public bool Saved { get; set; }                      // true if an entity was persisted
        public object? Entity { get; set; }                  // the saved DTO, if any
        public string? RawJson { get; set; }                 // for debugging
    }

    public class AssistantStatusDto
    {
        public string ActiveProvider { get; set; } = "none";
        public bool OllamaAvailable { get; set; }
        public bool GroqConfigured { get; set; }
    }

    public class AssistantMessageDto
    {
        public int Id { get; set; }
        public string Role { get; set; } = string.Empty; // user | assistant
        public string Content { get; set; } = string.Empty;
        public string? Intent { get; set; }
        public string? SavedEntityType { get; set; }
        public int? SavedEntityId { get; set; }
        public string? Provider { get; set; }
        public string? Model { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
