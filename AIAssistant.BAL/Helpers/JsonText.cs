namespace AIAssistant.BAL.Helpers
{
    /// <summary>
    /// Helpers for pulling a clean JSON object out of an LLM response that may be
    /// wrapped in markdown fences or padded with prose — needed because not every
    /// model supports strict JSON-output mode.
    /// </summary>
    public static class JsonText
    {
        public static string Extract(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "{}";
            var s = raw.Trim();

            // Strip a leading ```json / ``` fence and its closing fence.
            if (s.StartsWith("```"))
            {
                var firstNewline = s.IndexOf('\n');
                if (firstNewline >= 0) s = s[(firstNewline + 1)..];
                var closing = s.LastIndexOf("```", StringComparison.Ordinal);
                if (closing >= 0) s = s[..closing];
                s = s.Trim();
            }

            // Grab the outermost { ... } so trailing/leading prose is ignored.
            var start = s.IndexOf('{');
            var end = s.LastIndexOf('}');
            if (start >= 0 && end > start) return s[start..(end + 1)];

            return s;
        }
    }
}
