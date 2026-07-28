using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AIAssistant.BAL.Helpers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AIAssistant.BAL.Services.AI
{
    public class GroqProvider : IAiProvider
    {
        private readonly HttpClient _http;
        private readonly GroqOptions _opts;
        private readonly ILogger<GroqProvider> _log;

        public GroqProvider(HttpClient http, IOptions<AiOptions> opts, ILogger<GroqProvider> log)
        {
            _opts = opts.Value.Groq;
            _log = log;
            _http = http;
            _http.BaseAddress = new Uri(_opts.BaseUrl);
            _http.Timeout = TimeSpan.FromSeconds(_opts.TimeoutSeconds);
            if (!string.IsNullOrWhiteSpace(_opts.ApiKey))
            {
                _http.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", _opts.ApiKey);
            }
        }

        public string Name => "groq";
        public bool IsEnabled => _opts.Enabled && !string.IsNullOrWhiteSpace(_opts.ApiKey);

        public Task<bool> PingAsync(CancellationToken ct = default)
            => Task.FromResult(IsEnabled);

        public async Task<AiResult> ChatJsonAsync(string systemPrompt, string userMessage, CancellationToken ct = default)
        {
            if (!IsEnabled)
                throw new ServiceException("Groq API key is not configured.", 503);

            // First try with strict JSON-output mode. Some Groq models reject
            // response_format ("This model does not support JSON output") with a
            // 400 — in that case retry without it (the prompt still asks for JSON
            // and callers parse leniently).
            var (ok, content, status, err) = await TryChatAsync(systemPrompt, userMessage, useJsonFormat: true, ct);
            if (!ok && status == System.Net.HttpStatusCode.BadRequest &&
                err.Contains("JSON", StringComparison.OrdinalIgnoreCase))
            {
                _log.LogInformation("Groq model {Model} rejected JSON mode; retrying without response_format.", _opts.Model);
                (ok, content, status, err) = await TryChatAsync(systemPrompt, userMessage, useJsonFormat: false, ct);
            }

            if (!ok)
            {
                _log.LogWarning("Groq returned {Status}: {Err}", status, err);
                throw new ServiceException($"Groq error: {status}", 502);
            }

            return new AiResult { Content = content, ProviderName = Name, Model = _opts.Model };
        }

        private async Task<(bool ok, string content, System.Net.HttpStatusCode status, string err)> TryChatAsync(
            string systemPrompt, string userMessage, bool useJsonFormat, CancellationToken ct)
        {
            object body = useJsonFormat
                ? new
                {
                    model = _opts.Model,
                    temperature = 0.3,
                    response_format = new { type = "json_object" },
                    messages = new[]
                    {
                        new { role = "system", content = systemPrompt },
                        new { role = "user", content = userMessage }
                    }
                }
                : new
                {
                    model = _opts.Model,
                    temperature = 0.3,
                    messages = new[]
                    {
                        new { role = "system", content = systemPrompt },
                        new { role = "user", content = userMessage }
                    }
                };

            using var res = await _http.PostAsJsonAsync("/openai/v1/chat/completions", body, ct);
            var raw = await res.Content.ReadAsStringAsync(ct);
            if (!res.IsSuccessStatusCode)
                return (false, string.Empty, res.StatusCode, raw);

            using var doc = JsonDocument.Parse(raw);
            var content = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString() ?? "{}";

            return (true, content, res.StatusCode, string.Empty);
        }
    }
}
