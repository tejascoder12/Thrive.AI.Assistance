namespace AIAssistant.BAL.DTOs
{
    public class DashboardDto
    {
        public DateTime Date { get; set; }
        public UserDto User { get; set; } = new();
        public StudyStatsBlock Study { get; set; } = new();
        public SleepStatsBlock Sleep { get; set; } = new();
        public RunStatsBlock Run { get; set; } = new();
        public FoodStatsBlock Food { get; set; } = new();
        public int ProductivityScore { get; set; }
        public List<string> AIRecommendations { get; set; } = new();
        public List<ReminderResponseDto> UpcomingReminders { get; set; } = new();

        /// <summary>Latest stored AI insights (weekly-report suggestions etc.).</summary>
        public List<InsightDto> Insights { get; set; } = new();

        /// <summary>Active goal progress for the current period.</summary>
        public List<GoalProgressDto> GoalProgress { get; set; } = new();
    }

    public class InsightDto
    {
        public int Id { get; set; }
        public string Category { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public string Priority { get; set; } = "Medium";
        public DateTime GeneratedAt { get; set; }
    }

    public class StudyStatsBlock
    {
        public int TodayMinutes { get; set; }
        public int WeekMinutes { get; set; }
        public double AverageFocus { get; set; }
        public string? TopSubject { get; set; }
    }

    public class SleepStatsBlock
    {
        public int LastNightMinutes { get; set; }
        public int Last7DayAverageMinutes { get; set; }
        public double AverageQuality { get; set; }
    }

    public class RunStatsBlock
    {
        public double TodayKm { get; set; }
        public double WeekKm { get; set; }
        public int TodayCalories { get; set; }
        public int WeekCalories { get; set; }
    }

    public class FoodStatsBlock
    {
        public int TodayCalories { get; set; }      // consumed today
        public int TodayJunkCount { get; set; }
        public int TodayBurnedCalories { get; set; } // run + activity MET burn for today
        public int TodayNetCalories { get; set; }    // consumed - burned (can be negative)
    }
}
