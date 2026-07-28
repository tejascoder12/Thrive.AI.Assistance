namespace AIAssistant.BAL.Helpers
{
    // Lightweight context object passed by controllers to services so the
    // BAL never needs to know about HttpContext directly.
    public class CurrentUser
    {
        public int Id { get; set; }
        public string Email { get; set; } = string.Empty;
    }
}
