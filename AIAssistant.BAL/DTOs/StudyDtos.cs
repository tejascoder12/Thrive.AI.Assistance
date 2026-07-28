using System.ComponentModel.DataAnnotations;

namespace AIAssistant.BAL.DTOs
{
    public class StudySessionCreateDto
    {
        [Required, MaxLength(120)]
        public string Subject { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? Topic { get; set; }

        public DateTime? SessionStart { get; set; }
        public DateTime? SessionEnd { get; set; }

        // If start/end omitted, duration alone can be passed.
        public int? DurationMinutes { get; set; }

        [Range(0, 10)]
        public int FocusScore { get; set; } = 5;

        public string? Notes { get; set; }
    }

    public class StudySessionResponseDto
    {
        public int Id { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string? Topic { get; set; }
        public DateTime SessionStart { get; set; }
        public DateTime? SessionEnd { get; set; }
        public int DurationMinutes { get; set; }
        public int FocusScore { get; set; }
        public string? Notes { get; set; }
    }

    public class StudySubjectTotalDto
    {
        public string Subject { get; set; } = string.Empty;
        public int TotalMinutes { get; set; }
        public int Sessions { get; set; }
        public double AverageFocus { get; set; }
    }

    public class StudyAnalyticsDto
    {
        public int TotalMinutes { get; set; }
        public int TotalSessions { get; set; }
        public double AverageFocus { get; set; }
        public List<StudySubjectTotalDto> BySubject { get; set; } = new();
        public List<DailyTotalDto> Last7Days { get; set; } = new();
    }

    public class StudyRecommendationDto
    {
        public string Message { get; set; } = string.Empty;
        public List<string> WeakSubjects { get; set; } = new();
        public List<string> StrongSubjects { get; set; } = new();
    }
}
