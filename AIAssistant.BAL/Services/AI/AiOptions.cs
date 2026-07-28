namespace AIAssistant.BAL.Services.AI
{
    public class AiOptions
    {
        public const string SectionName = "Ai";

        // "ollama" or "groq" — explicit preferred provider; router still falls back.
        public string PreferredProvider { get; set; } = "ollama";

        public OllamaOptions Ollama { get; set; } = new();
        public GroqOptions Groq { get; set; } = new();
    }

    public class OllamaOptions
    {
        public string BaseUrl { get; set; } = "http://localhost:11434";
        public string Model { get; set; } = "llama3.1:8b";
        public int TimeoutSeconds { get; set; } = 60;
        public bool Enabled { get; set; } = true;
    }

    public class GroqOptions
    {
        public string BaseUrl { get; set; } = "https://api.groq.com";
        public string Model { get; set; } = "llama-3.3-70b-versatile";
        public string ApiKey { get; set; } = string.Empty;
        public int TimeoutSeconds { get; set; } = 30;
        public bool Enabled { get; set; } = true;
    }
}
