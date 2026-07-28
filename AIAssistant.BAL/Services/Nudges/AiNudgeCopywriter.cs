using System.Text.Json;
using AIAssistant.BAL.Helpers;
using AIAssistant.BAL.Services.AI;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace AIAssistant.BAL.Services.Nudges
{
    public interface INudgeCopywriter
    {
        /// <summary>
        /// Asks the LLM to personalise a nudge's title/body using a short user
        /// context. Returns null on any failure/timeout so the caller falls back
        /// to the canned copy. Result is cached per (user, kind, day).
        /// </summary>
        Task<(string Title, string Body)?> TryGenerateAsync(
            int userId, string kind, string defaultTitle, string defaultBody,
            string userContextSummary, CancellationToken ct = default);
    }

    public class AiNudgeCopywriter : INudgeCopywriter
    {
        // Hard budget so a slow LLM can never stall the background nudge tick.
        private static readonly TimeSpan Budget = TimeSpan.FromSeconds(4);

        private const string SystemPrompt = @"You write ONE short push notification for a productivity app.
Input JSON: { kind, defaultTitle, defaultBody, userContext }.
Return ONLY JSON: {""title"":""..."",""body"":""...""}.
Constraints:
- title at most 40 characters, body at most 120 characters.
- Friendly, second person, motivating — never guilt-trip.
- Reference one concrete number from userContext when available.
- Keep the same purpose as the default copy.";

        private readonly IAiRouter _ai;
        private readonly IMemoryCache _cache;
        private readonly ILogger<AiNudgeCopywriter> _log;

        public AiNudgeCopywriter(IAiRouter ai, IMemoryCache cache, ILogger<AiNudgeCopywriter> log)
        {
            _ai = ai;
            _cache = cache;
            _log = log;
        }

        public async Task<(string Title, string Body)?> TryGenerateAsync(
            int userId, string kind, string defaultTitle, string defaultBody,
            string userContextSummary, CancellationToken ct = default)
        {
            var cacheKey = $"nudge-copy:{userId}:{kind}:{DateTime.UtcNow:yyyyMMdd}";
            if (_cache.TryGetValue<(string, string)>(cacheKey, out var cached))
                return cached;

            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(Budget);

                var input = JsonSerializer.Serialize(new
                {
                    kind,
                    defaultTitle,
                    defaultBody,
                    userContext = userContextSummary,
                });

                var ai = await _ai.ChatJsonAsync(SystemPrompt, input, cts.Token);
                using var doc = JsonDocument.Parse(JsonText.Extract(ai.Content));
                var title = doc.RootElement.TryGetProperty("title", out var t) ? t.GetString() : null;
                var body = doc.RootElement.TryGetProperty("body", out var b) ? b.GetString() : null;

                if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(body))
                    return null;
                if (title.Length > 60) title = title[..60];
                if (body.Length > 160) body = body[..160];

                var result = (title!, body!);
                // SizeLimit is configured on the shared cache, so every entry needs a size.
                _cache.Set(cacheKey, result, new MemoryCacheEntryOptions
                {
                    Size = 1,
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24),
                });
                return result;
            }
            catch (Exception ex)
            {
                _log.LogDebug(ex, "Nudge copywriter fell back to canned text (kind={Kind})", kind);
                return null;
            }
        }
    }
}
