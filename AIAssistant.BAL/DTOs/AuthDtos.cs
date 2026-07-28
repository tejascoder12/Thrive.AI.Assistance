using System.ComponentModel.DataAnnotations;

namespace AIAssistant.BAL.DTOs
{
    public class RegisterDto
    {
        [Required, EmailAddress, MaxLength(120)]
        public string Email { get; set; } = string.Empty;

        [Required, MaxLength(120)]
        public string FullName { get; set; } = string.Empty;

        [Required, MinLength(6), MaxLength(100)]
        public string Password { get; set; } = string.Empty;

        // Body metrics captured at sign-up so calorie-burn math is accurate from
        // day one. Optional (users can complete them later in Profile), but the
        // app should prompt for them on the registration screen.
        [Range(20, 400)]
        public double? WeightKg { get; set; }

        [Range(50, 260)]
        public double? HeightCm { get; set; }

        [Range(5, 120)]
        public int? Age { get; set; }

        [MaxLength(10)]
        public string? Gender { get; set; }   // male | female | other
    }

    public class LoginDto
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }

    public class RefreshRequestDto
    {
        [Required]
        public string RefreshToken { get; set; } = string.Empty;
    }

    public class LogoutRequestDto
    {
        [Required]
        public string RefreshToken { get; set; } = string.Empty;
    }

    public class TokenResponseDto
    {
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime AccessTokenExpiresAt { get; set; }
        public UserDto User { get; set; } = new();
    }

    public class UserDto
    {
        public int Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
    }
}
