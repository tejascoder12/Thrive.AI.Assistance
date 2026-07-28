namespace AIAssistant.BAL.Helpers
{
    /// <summary>
    /// Per-request client metadata populated by ClientContextMiddleware from
    /// request headers. Registered scoped so any service can inject it.
    /// </summary>
    public class ClientContext
    {
        /// <summary>
        /// The client device's offset from UTC in minutes (east positive; IST = +330),
        /// taken from the X-Timezone-Offset header. Null when the client didn't send it.
        /// </summary>
        public int? TimezoneOffsetMinutes { get; set; }
    }
}
