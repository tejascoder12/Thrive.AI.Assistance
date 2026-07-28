using System.Net.Http.Json;
using System.Text.Json;
using AIAssistant.BAL.Helpers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AIAssistant.BAL.Services.AI
{
    public class OllamaProvider : IAiProvider
    {
        private readonly HttpClient _http;
        private readonly OllamaOptions _opts;
        private readonly ILogger<OllamaProvider> _log;

        public OllamaProvider(HttpClient http, IOptions<AiOptions> opts, ILogger<OllamaProvider> log)
        {
            _opts = opts.Value.Ollama;
            _log = log;
            _http = http;
            _http.BaseAddress = new Uri(_opts.BaseUrl);
            _http.Timeout = TimeSpan.FromSeconds(_opts.TimeoutSeconds);
        }

        public string Name => "ollama";
        public bool IsEnabled => _opts.Enabled;

        public async Task<bool> PingAsync(CancellationToken ct = default)
        {
            if (!IsEnabled) return false;
            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(TimeSpan.FromSeconds(2));
                var res = await _http.GetAsync("/api/tags", cts.Token);
                return res.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<AiResult> ChatJsonAsync(string systemPrompt, string userMessage, CancellationToken ct = default)
        {
            var body = new
            {
                model = _opts.Model,
                stream = false,
                format = "json",
                messages = new[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userMessage }
                },
                options = new { temperature = 0.2 }
            };

            using var res = await _http.PostAsJsonAsync("/api/chat", body, ct);
            if (!res.IsSuccessStatusCode)
            {
                var err = await res.Content.ReadAsStringAsync(ct);
                _log.LogWarning("Ollama returned {Status}: {Err}", res.StatusCode, err);
                throw new ServiceException($"Ollama error: {res.StatusCode}", 502);
            }

            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
            var content = doc.RootElement.GetProperty("message").GetProperty("content").GetString() ?? "{}";
            return new AiResult { Content = content, ProviderName = Name, Model = _opts.Model };
        }
    }
}
