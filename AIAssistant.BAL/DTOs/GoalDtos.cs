using System.ComponentModel.DataAnnotations;

namespace AIAssistant.BAL.DTOs
{
    public class GoalCreateDto
    {
        /// <summary>study | run | sleep | water | food | custom</summary>
        [Required, MaxLength(20)]
        public string Category { get; set; } = "custom";

        [Range(0.1, 100000)]
        public double TargetValue { get; set; }

        /// <summary>minutes | km | hours | glasses | calories</summary>
        [Required, MaxLength(20)]
        public string Unit { get; set; } = "minutes";

        /// <summary>daily | weekly</summary>
        [Required, MaxLength(10)]
        public string Period { get; set; } = "daily";

        [MaxLength(300)]
        public string? Description { get; set; }
    }

    public class GoalUpdateDto
    {
        [Range(0.1, 100000)]
        public double? TargetValue { get; set; }

        [MaxLength(20)]
        public string? Unit { get; set; }

        [MaxLength(10)]
        public string? Period { get; set; }

        [MaxLength(300)]
        public string? Description { get; set; }

        public bool? IsActive { get; set; }
    }

    public class GoalResponseDto
    {
        public int Id { get; set; }
        public string Category { get; set; } = string.Empty;
        public double TargetValue { get; set; }
        public string Unit { get; set; } = string.Empty;
        public string Period { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class GoalProgressDto
    {
        public int GoalId { get; set; }
        public string Category { get; set; } = string.Empty;
        public double TargetValue { get; set; }
        public string Unit { get; set; } = string.Empty;
        public string Period { get; set; } = string.Empty;
        public string? Description { get; set; }

        /// <summary>Actual value accumulated in the current period.</summary>
        public double CurrentValue { get; set; }

        /// <summary>0–100 (capped).</summary>
        public int PercentComplete { get; set; }
    }
}
