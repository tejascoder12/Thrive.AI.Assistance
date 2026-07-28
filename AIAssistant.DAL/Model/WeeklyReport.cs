using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AIAssistant.DAL.Model
{
    /// <summary>
    /// AI-generated weekly performance report. One row per user per local week
    /// (unique on UserId + WeekStartDate).
    /// </summary>
    public class WeeklyReport
    {
        [Key]
        public int Id { get; set; }

        /// <summary>Monday of the user-local week the report covers (date only).</summary>
        [Required]
        public DateTime WeekStartDate { get; set; }

        /// <summary>Serialized WeeklyStatsDto snapshot used to generate the report.</summary>
        [Required]
        public string StatsJson { get; set; } = string.Empty;

        /// <summary>AI prose analysis of the week.</summary>
        [Required]
        public string AnalysisText { get; set; } = string.Empty;

        /// <summary>JSON array of {category,text,priority} suggestions.</summary>
        [Required]
        public string SuggestionsJson { get; set; } = "[]";

        /// <summary>LLM provider that produced the analysis ("rules" for fallback).</summary>
        [MaxLength(40)]
        public string Provider { get; set; } = string.Empty;

        [MaxLength(80)]
        public string Model { get; set; } = string.Empty;

        public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }
    }
}
