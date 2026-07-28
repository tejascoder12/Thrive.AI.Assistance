namespace AIAssistant.BAL.Helpers
{
    // Central place for all user-facing strings (validation errors, AI tips, verdicts).
    // Reference these from services and controllers instead of inlining literals.
    public static class Messages
    {
        public static class Auth
        {
            public const string EmailAlreadyRegistered = "Email already registered.";
            public const string InvalidCredentials = "Invalid credentials.";
            public const string InvalidRefreshToken = "Invalid refresh token.";
            public const string RefreshTokenExpiredOrRevoked = "Refresh token expired or revoked.";
            public const string UserNotFound = "User not found.";
            public const string LoggedOut = "Logged out.";
        }

        public static class Common
        {
            public const string NotFound = "Resource not found.";
            public const string Unauthorized = "Unauthorized.";
            public const string InvalidInput = "Invalid input.";
        }

        public static class Activity
        {
            public const string TypeRequired = "Activity type is required.";
        }

        public static class Study
        {
            public const string SubjectRequired = "Subject is required.";
            public const string DurationOrEndRequired = "Either DurationMinutes or SessionEnd is required.";
            public const string NoSessionsYet = "No study sessions yet. Start with a 25-minute focused block today.";
            public const string LightStudyDay = "Light study day. Aim for one 45-minute deep-work block.";
            public const string GoodCadence = "Good cadence — keep the same rhythm this week.";
            public const string LowFocusTemplate = "Focus has been low ({0}/10). Try shorter 25-min sessions with breaks.";
            public const string SpendMoreOnTemplate = "Spend more time this week on: {0}.";
        }

        public static class Health
        {
            public const string RunNeedsDistanceOrDuration = "Run must have at least a distance or duration.";
            public const string WakeAfterSleep = "WakeTime must be after SleepTime.";
            public const string LowSleep = "You're averaging under 6h of sleep — aim for 7-9h tonight.";
            public const string LowSleepQuality = "Sleep quality is low — avoid screens 30 min before bed.";
            public const string FewerRuns = "Fewer than 3 runs this week — add a 20-min easy run.";
            public const string ShortDistance = "Weekly distance under 10km — try extending one run.";
            public const string Balanced = "Health metrics look balanced. Keep your current routine.";
        }

        public static class Food
        {
            public const string FoodNameRequired = "FoodName is required.";
            public const string JunkOverHealthy = "Junk food entries outweighed healthy ones this week — swap one snack for a fruit.";
            public const string HighDailyCalories = "Daily calories trending high — consider lighter dinners.";
            public const string NoBreakfast = "No breakfast logged — start the day with a protein-rich breakfast.";
            public const string Balanced = "Eating pattern looks balanced. Stay hydrated and keep variety.";
        }

        public static class Reminder
        {
            public const string TitleRequired = "Title is required.";
            public const string FutureDateRequired = "RemindAt must be in the future.";
            public const string NotFound = "Reminder not found.";
        }

        public static class Productivity
        {
            public const string Excellent = "Excellent day — keep the momentum.";
            public const string Solid = "Solid day. Trim distractions tomorrow.";
            public const string Mixed = "Mixed day. Aim for more focused study tomorrow.";
            public const string Tough = "Tough day. Reset with sleep and one focused session.";
        }

        public static class Assistant
        {
            public const string MessageRequired = "Tell me what you did - e.g., 'I ran 5 km in 30 min' or 'I studied OOPs for 2 hours'.";
            public const string ParseFailed = "The AI returned an unparseable response. Try rephrasing.";
            public const string DispatchFailed = "Parsed your message, but saving it failed. Try again.";
            public const string NoProvider = "No AI provider is available. Start Ollama or configure Groq.";
            public const string FollowUpPrompt = "Want to add another reminder or log something else?";
            public const string NothingToComplete = "I couldn't find a pending reminder to mark complete.";
            public const string ReminderTimeInPast = "That time is already in the past — when should I remind you? Try something like 'tomorrow 6pm' or 'in 30 minutes'.";
            public const string SaveFailedFriendly = "I couldn't save that ({0}). Try rephrasing with a specific time or value.";
        }

        public static class Notification
        {
            public const string NotFound = "Notification not found.";
            public const string DeviceTokenRequired = "Device token is required.";
        }
    }
}
