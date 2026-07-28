using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Helpers;
using AIAssistant.DAL.Data;
using Microsoft.EntityFrameworkCore;

namespace AIAssistant.BAL.Services
{
    public class ProfileService : IProfileService
    {
        private static readonly HashSet<string> Genders =
            new(StringComparer.OrdinalIgnoreCase) { "male", "female", "other" };

        private readonly AppDbContext _db;
        public ProfileService(AppDbContext db) { _db = db; }

        public async Task<ProfileDto> GetAsync(int userId, CancellationToken ct = default)
        {
            var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct)
                ?? throw new ServiceException(Messages.Auth.UserNotFound, 404);
            return Map(user.Id, user.Email, user.FullName, user.WeightKg, user.HeightCm, user.Age, user.Gender);
        }

        public async Task<ProfileDto> UpdateAsync(int userId, ProfileUpdateDto dto, CancellationToken ct = default)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct)
                ?? throw new ServiceException(Messages.Auth.UserNotFound, 404);

            if (dto.WeightKg.HasValue && dto.WeightKg.Value != user.WeightKg)
            {
                user.WeightKg = dto.WeightKg.Value;
                // Append to weight history for the trend chart.
                _db.WeightLogs.Add(new DAL.Model.WeightLog { UserId = userId, WeightKg = dto.WeightKg.Value });
            }
            if (dto.HeightCm.HasValue) user.HeightCm = dto.HeightCm.Value;
            if (dto.Age.HasValue) user.Age = dto.Age.Value;
            if (!string.IsNullOrWhiteSpace(dto.Gender))
            {
                var g = dto.Gender.Trim().ToLowerInvariant();
                user.Gender = Genders.Contains(g) ? g : "other";
            }

            await _db.SaveChangesAsync(ct);
            return Map(user.Id, user.Email, user.FullName, user.WeightKg, user.HeightCm, user.Age, user.Gender);
        }

        private static ProfileDto Map(int id, string email, string fullName,
            double? weightKg, double? heightCm, int? age, string? gender)
        {
            double? bmi = (weightKg.HasValue && heightCm is > 0)
                ? Math.Round(weightKg.Value / Math.Pow(heightCm.Value / 100.0, 2), 1)
                : null;

            // Mifflin-St Jeor resting metabolic rate (kcal/day).
            int? bmr = null;
            if (weightKg.HasValue && heightCm.HasValue && age.HasValue)
            {
                var s = string.Equals(gender, "female", StringComparison.OrdinalIgnoreCase) ? -161 : 5;
                bmr = (int)Math.Round(10 * weightKg.Value + 6.25 * heightCm.Value - 5 * age.Value + s);
            }

            return new ProfileDto
            {
                Id = id,
                Email = email,
                FullName = fullName,
                WeightKg = weightKg,
                HeightCm = heightCm,
                Age = age,
                Gender = gender,
                Bmi = bmi,
                BmrCalories = bmr,
            };
        }
    }
}
