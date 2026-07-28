using System.ComponentModel.DataAnnotations;

namespace AIAssistant.BAL.DTOs
{
    public class ProfileDto
    {
        public int Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public double? WeightKg { get; set; }
        public double? HeightCm { get; set; }
        public int? Age { get; set; }
        public string? Gender { get; set; }

        // Derived, read-only.
        public double? Bmi { get; set; }
        public int? BmrCalories { get; set; }   // Mifflin-St Jeor resting burn/day
    }

    public class ProfileUpdateDto
    {
        [Range(20, 400)]
        public double? WeightKg { get; set; }

        [Range(50, 260)]
        public double? HeightCm { get; set; }

        [Range(5, 120)]
        public int? Age { get; set; }

        [MaxLength(10)]
        public string? Gender { get; set; }   // male | female | other
    }
}
