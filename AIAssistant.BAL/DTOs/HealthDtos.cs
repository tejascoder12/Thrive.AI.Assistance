using System.ComponentModel.DataAnnotations;

namespace AIAssistant.BAL.DTOs
{
    public class RunCreateDto
    {
        [Range(0, 200)]
        public double DistanceKm { get; set; }

        [Range(0, 1440)]
        public int DurationMinutes { get; set; }

        public int Calories { get; set; }
        public int Steps { get; set; }

        public DateTime? RunDate { get; set; }
    }

    public class RunResponseDto
    {
        public int Id { get; set; }
        public double DistanceKm { get; set; }
        public int DurationMinutes { get; set; }
        public int Calories { get; set; }
        public int Steps { get; set; }
        public DateTime RunDate { get; set; }
    }

    public class SleepCreateDto
    {
        [Required]
        public DateTime SleepTime { get; set; }

        [Required]
        public DateTime WakeTime { get; set; }

        [Range(0, 10)]
        public int QualityScore { get; set; } = 7;
    }

    public class SleepResponseDto
    {
        public int Id { get; set; }
        public DateTime SleepTime { get; set; }
        public DateTime WakeTime { get; set; }
        public int DurationMinutes { get; set; }
        public int QualityScore { get; set; }
    }

    public class HealthSummaryDto
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public double TotalDistanceKm { get; set; }
        public int TotalRunMinutes { get; set; }
        public int TotalCalories { get; set; }
        public int TotalSteps { get; set; }
        public int AverageSleepMinutes { get; set; }
        public double AverageSleepQuality { get; set; }
        public int RunsCount { get; set; }
        public int SleepsCount { get; set; }
    }

    public class HealthRecommendationDto
    {
        public string Message { get; set; } = string.Empty;
        public List<string> Tips { get; set; } = new();
    }
}
