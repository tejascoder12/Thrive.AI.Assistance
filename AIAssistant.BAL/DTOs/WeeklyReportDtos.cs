namespace AIAssistant.BAL.DTOs
{
    /// <summary>Aggregated last-7-day stats fed to the LLM and returned to the FE.</summary>
    public class WeeklyStatsDto
    {
        public DateTime WeekStartDate { get; set; }
        public DateTime WeekEndDate { get; set; }

        // Per-day arrays, index 0 = Monday (user-local days).
        public List<string> DayLabels { get; set; } = new();
        public List<int> StudyMinutesPerDay { get; set; } = new();
        public List<double> RunKmPerDay { get; set; } = new();
        public List<int> SleepMinutesPerDay { get; set; } = new();
        public List<int> CaloriesPerDay { get; set; } = new();
        public List<int> JunkCountPerDay { get; set; } = new();
        public List<int> ProductivityScorePerDay { get; set; } = new();

        // Totals / aggregates.
        public int TotalStudyMinutes { get; set; }
        public double AverageFocus { get; set; }
        public string? TopSubject { get; set; }
        public double TotalRunKm { get; set; }
        public int AverageSleepMinutes { get; set; }
        public double AverageSleepQuality { get; set; }
        public int TotalCalories { get; set; }
        public int TotalJunkCount { get; set; }
        public int RemindersCompleted { get; set; }
        public int RemindersMissed { get; set; }
        public int AverageProductivityScore { get; set; }

        // Previous week, for deltas.
        public int PrevWeekStudyMinutes { get; set; }
        public double PrevWeekRunKm { get; set; }
        public int PrevWeekAverageSleepMinutes { get; set; }
        public int PrevWeekJunkCount { get; set; }

        // Active goal progress so the analysis can reference targets.
        public List<GoalProgressDto> Goals { get; set; } = new();
    }

    public class WeeklySuggestionDto
    {
        public string Category { get; set; } = "Productivity";
        public string Text { get; set; } = string.Empty;
        public string Priority { get; set; } = "Medium";
    }

    public class WeeklyReportDto
    {
        public int Id { get; set; }
        public DateTime WeekStartDate { get; set; }
        public WeeklyStatsDto Stats { get; set; } = new();
        public string Analysis { get; set; } = string.Empty;
        public List<WeeklySuggestionDto> Suggestions { get; set; } = new();
        public string Provider { get; set; } = string.Empty;
        public DateTime GeneratedAt { get; set; }
    }

    public class WeeklyReportListItemDto
    {
        public int Id { get; set; }
        public DateTime WeekStartDate { get; set; }
        public DateTime GeneratedAt { get; set; }
    }
}
