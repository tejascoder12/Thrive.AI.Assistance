namespace AIAssistant.BAL.Services.AI
{
    public class AiResult
    {
        public string Content { get; set; } = string.Empty;
        public string ProviderName { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
    }

    public interface IAiProvider
    {
        string Name { get; }
        bool IsEnabled { get; }

        /// <summary>Returns true if the provider is reachable right now.</summary>
        Task<bool> PingAsync(CancellationToken ct = default);

        /// <summary>
        /// Sends a chat message expecting a JSON object back. <paramref name="systemPrompt"/>
        /// is the parser instructions; <paramref name="userMessage"/> is the raw user input.
        /// </summary>
        Task<AiResult> ChatJsonAsync(string systemPrompt, string userMessage, CancellationToken ct = default);
    }
}
