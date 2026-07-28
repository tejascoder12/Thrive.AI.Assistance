using AIAssistant.BAL.Helpers;

namespace AIAssistant.API.Middleware
{
    /// <summary>
    /// Reads client metadata headers into the scoped ClientContext so services
    /// (assistant, nudges) can resolve times in the user's local timezone.
    /// </summary>
    public class ClientContextMiddleware
    {
        public const string TimezoneHeader = "X-Timezone-Offset";

        private readonly RequestDelegate _next;

        public ClientContextMiddleware(RequestDelegate next) { _next = next; }

        public async Task Invoke(HttpContext ctx, ClientContext clientContext)
        {
            if (ctx.Request.Headers.TryGetValue(TimezoneHeader, out var raw) &&
                int.TryParse(raw.ToString(), out var offset))
            {
                // Valid UTC offsets span -12:00 .. +14:00.
                clientContext.TimezoneOffsetMinutes = Math.Clamp(offset, -720, 840);
            }
            await _next(ctx);
        }
    }
}
