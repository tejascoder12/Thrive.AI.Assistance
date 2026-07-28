using System.ComponentModel.DataAnnotations;

namespace AIAssistant.BAL.DTOs
{
    public class ActivityCreateDto
    {
        [Required, MaxLength(50)]
        public string Type { get; set; } = string.Empty;

        [Required]
        public DateTime StartTime { get; set; }

        public DateTime? EndTime { get; set; }

        [MaxLength(50)]
        public string? Device { get; set; }

        public string? Notes { get; set; }
    }

    public class ActivityResponseDto
    {
        public int Id { get; set; }
        public string Type { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public int DurationMinutes { get; set; }
        public string? Device { get; set; }
        public string? Notes { get; set; }
    }

    public class ActivityTypeTotalDto
    {
        public string Type { get; set; } = string.Empty;
        public int TotalMinutes { get; set; }
        public int Count { get; set; }
    }

    public class DailyActivityDto
    {
        public DateTime Date { get; set; }
        public int TotalMinutes { get; set; }
        public List<ActivityTypeTotalDto> ByType { get; set; } = new();
        public List<ActivityResponseDto> Activities { get; set; } = new();
    }

    public class WeeklyActivityDto
    {
        public DateTime WeekStart { get; set; }
        public DateTime WeekEnd { get; set; }
        public int TotalMinutes { get; set; }
        public List<ActivityTypeTotalDto> ByType { get; set; } = new();
        public List<DailyTotalDto> ByDay { get; set; } = new();
    }

    public class DailyTotalDto
    {
        public DateTime Date { get; set; }
        public int TotalMinutes { get; set; }
    }

    public class ProductivityScoreDto
    {
        public DateTime Date { get; set; }
        public int Score { get; set; }                 // 0-100
        public int StudyMinutes { get; set; }
        public int RunMinutes { get; set; }
        public int SleepMinutes { get; set; }
        public int DistractingMinutes { get; set; }    // instagram + similar
        public string Verdict { get; set; } = string.Empty;
    }
}
