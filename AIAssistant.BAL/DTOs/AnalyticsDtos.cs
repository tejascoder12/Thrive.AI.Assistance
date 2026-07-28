namespace AIAssistant.BAL.DTOs
{
    public class CaloriePointDto
    {
        public DateTime Date { get; set; }
        public string Label { get; set; } = string.Empty;
        public int Consumed { get; set; }
        public int Burned { get; set; }
        public int Net => Consumed - Burned;
    }

    public class TrendPointDto
    {
        public DateTime Date { get; set; }
        public string Label { get; set; } = string.Empty;
        public double Value { get; set; }
    }

    public class NamedTotalDto
    {
        public string Name { get; set; } = string.Empty;
        public double Value { get; set; }
    }

    public class AnalyticsDto
    {
        public string Period { get; set; } = "week";       // today|week|month|year
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        // Headline totals for the range.
        public int TotalConsumed { get; set; }
        public int TotalBurned { get; set; }
        public int NetCalories { get; set; }
        public int TotalStudyMinutes { get; set; }
        public double TotalRunKm { get; set; }
        public int WorkoutSessions { get; set; }
        public int WaterCount { get; set; }

        // Series for charts.
        public List<CaloriePointDto> CalorieSeries { get; set; } = new();     // consumed vs burned per bucket
        public List<TrendPointDto> WaterTrend { get; set; } = new();
        public List<TrendPointDto> WeightTrend { get; set; } = new();
        public List<NamedTotalDto> TopActivities { get; set; } = new();       // minutes by type

        // Highlights.
        public string? MostActiveDay { get; set; }
        public string? TopActivity { get; set; }
        public double? LatestWeightKg { get; set; }
        public double? WeightChangeKg { get; set; }   // over the range
    }
}
