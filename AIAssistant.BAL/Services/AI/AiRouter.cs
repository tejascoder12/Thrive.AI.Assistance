using AIAssistant.BAL.Helpers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AIAssistant.BAL.Services.AI
{
    public interface IAiRouter
    {
        Task<AiResult> ChatJsonAsync(string systemPrompt, string userMessage, CancellationToken ct = default);
        Task<string> ActiveProviderAsync(CancellationToken ct = default);
        bool OllamaEnabled { get; }
        bool GroqEnabled { get; }
    }

    /// <summary>
    /// Tries the preferred provider first (default: Ollama). On failure or unavailability,
    /// falls back to the other configured provider.
    /// </summary>
    public class AiRouter : IAiRouter
    {
        private readonly OllamaProvider _ollama;
        private readonly GroqProvider _groq;
        private readonly AiOptions _opts;
        private readonly ILogger<AiRouter> _log;

        public AiRouter(
            OllamaProvider ollama,
            GroqProvider groq,
            IOptions<AiOptions> opts,
            ILogger<AiRouter> log)
        {
            _ollama = ollama;
            _groq = groq;
            _opts = opts.Value;
            _log = log;
        }

        public bool OllamaEnabled => _ollama.IsEnabled;
        public bool GroqEnabled => _groq.IsEnabled;

        public async Task<string> ActiveProviderAsync(CancellationToken ct = default)
        {
            var order = _ordered();
            foreach (var p in order)
            {
                if (await p.PingAsync(ct)) return p.Name;
            }
            return "none";
        }

        public async Task<AiResult> ChatJsonAsync(string systemPrompt, string userMessage, CancellationToken ct = default)
        {
            var order = _ordered();
            Exception? lastErr = null;

            foreach (var provider in order)
            {
                if (!provider.IsEnabled) continue;
                if (!await provider.PingAsync(ct))
                {
                    _log.LogInformation("Provider {Name} unavailable, trying next.", provider.Name);
                    continue;
                }
                try
                {
                    return await provider.ChatJsonAsync(systemPrompt, userMessage, ct);
                }
                catch (Exception ex)
                {
                    _log.LogWarning(ex, "Provider {Name} failed, trying next.", provider.Name);
                    lastErr = ex;
                }
            }

            throw new ServiceException(
                lastErr?.Message ?? "No AI provider is available. Start Ollama or configure Groq.",
                503);
        }

        private IAiProvider[] _ordered()
        {
            // Preferred first, then the other one.
            if (_opts.PreferredProvider.Equals("groq", StringComparison.OrdinalIgnoreCase))
                return new IAiProvider[] { _groq, _ollama };
            return new IAiProvider[] { _ollama, _groq };
        }
    }
}
