namespace AIAssistant.BAL.Services.Push
{
    public interface IFcmService
    {
        bool IsConfigured { get; }

        /// <summary>
        /// Sends the same notification to every token. Returns the number of
        /// tokens that accepted successfully (HTTP 200).
        /// </summary>
        Task<int> SendToTokensAsync(
            IEnumerable<string> tokens,
            string title,
            string body,
            IDictionary<string, string>? data = null,
            CancellationToken ct = default);
    }
}
