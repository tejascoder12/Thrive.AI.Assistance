using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Helpers;
using AIAssistant.BAL.Services.Nutrition;
using AIAssistant.DAL.Data;
using AIAssistant.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace AIAssistant.BAL.Services
{
    public class HealthService : IHealthService
    {
        private readonly AppDbContext _db;
        public HealthService(AppDbContext db) { _db = db; }

        public async Task<RunResponseDto> AddRunAsync(int userId, RunCreateDto dto)
        {
            if (dto.DurationMinutes <= 0 && dto.DistanceKm <= 0)
                throw new ServiceException(Messages.Health.RunNeedsDistanceOrDuration);

            // Auto-fill calories and steps when the client didn't provide them —
            // typical for AI-parsed messages like "ran 10km" that have no devices
            // measuring burn. Burn uses the user's real body metrics (MET formula).
            var profile = await _db.Users.Where(u => u.Id == userId)
                .Select(u => new { u.WeightKg, u.Age, u.Gender })
                .FirstOrDefaultAsync();
            var calories = dto.Calories > 0
                ? dto.Calories
                : CalorieBurnCalculator.CaloriesForRun(dto.DistanceKm, dto.DurationMinutes,
                    profile?.WeightKg, profile?.Age, profile?.Gender);
            var steps = dto.Steps > 0
                ? dto.Steps
                : CalorieBurnCalculator.StepsForDistance(dto.DistanceKm);

            var run = new RunLog
            {
                DistanceKm = dto.DistanceKm,
                DurationMinutes = dto.DurationMinutes,
                Calories = calories,
                Steps = steps,
                RunDate = dto.RunDate.HasValue
                    ? DateTime.SpecifyKind(dto.RunDate.Value, DateTimeKind.Utc)
                    : DateTime.UtcNow,
                UserId = userId
            };
            _db.RunLogs.Add(run);
            await _db.SaveChangesAsync();
            return MapRun(run);
        }

        public async Task<SleepResponseDto> AddSleepAsync(int userId, SleepCreateDto dto)
        {
            var sleep = DateTime.SpecifyKind(dto.SleepTime, DateTimeKind.Utc);
            var wake = DateTime.SpecifyKind(dto.WakeTime, DateTimeKind.Utc);
            if (wake <= sleep)
                throw new ServiceException(Messages.Health.WakeAfterSleep);

            var entity = new SleepLog
            {
                SleepTime = sleep,
                WakeTime = wake,
                DurationMinutes = (int)(wake - sleep).TotalMinutes,
                QualityScore = dto.QualityScore,
                UserId = userId
            };
            _db.SleepLogs.Add(entity);
            await _db.SaveChangesAsync();
            return MapSleep(entity);
        }

        public async Task<List<RunResponseDto>> GetRunsAsync(int userId, DateTime? from, DateTime? to)
        {
            var q = _db.RunLogs.AsNoTracking().Where(r => r.UserId == userId);
            if (from.HasValue) q = q.Where(r => r.RunDate >= from.Value);
            if (to.HasValue) q = q.Where(r => r.RunDate < to.Value);
            var list = await q.OrderByDescending(r => r.RunDate).ToListAsync();
            return list.Select(MapRun).ToList();
        }

        public async Task<List<SleepResponseDto>> GetSleepsAsync(int userId, DateTime? from, DateTime? to)
        {
            var q = _db.SleepLogs.AsNoTracking().Where(s => s.UserId == userId);
            if (from.HasValue) q = q.Where(s => s.SleepTime >= from.Value);
            if (to.HasValue) q = q.Where(s => s.SleepTime < to.Value);
            var list = await q.OrderByDescending(s => s.SleepTime).ToListAsync();
            return list.Select(MapSleep).ToList();
        }

        public async Task<HealthSummaryDto> GetSummaryAsync(int userId, int days)
        {
            if (days <= 0) days = 7;
            var to = DateTime.UtcNow;
            var from = to.AddDays(-days);

            var runs = await _db.RunLogs.AsNoTracking()
                .Where(r => r.UserId == userId && r.RunDate >= from && r.RunDate <= to)
                .ToListAsync();

            var sleeps = await _db.SleepLogs.AsNoTracking()
                .Where(s => s.UserId == userId && s.SleepTime >= from && s.SleepTime <= to)
                .ToListAsync();

            return new HealthSummaryDto
            {
                From = from,
                To = to,
                TotalDistanceKm = Math.Round(runs.Sum(r => r.DistanceKm), 2),
                TotalRunMinutes = runs.Sum(r => r.DurationMinutes),
                TotalCalories = runs.Sum(r => r.Calories),
                TotalSteps = runs.Sum(r => r.Steps),
                RunsCount = runs.Count,
                SleepsCount = sleeps.Count,
                AverageSleepMinutes = sleeps.Count == 0 ? 0 : (int)sleeps.Average(s => s.DurationMinutes),
                AverageSleepQuality = sleeps.Count == 0 ? 0 : Math.Round(sleeps.Average(s => (double)s.QualityScore), 2)
            };
        }

        public async Task<HealthRecommendationDto> GetRecommendationAsync(int userId)
        {
            var summary = await GetSummaryAsync(userId, 7);
            var tips = new List<string>();

            if (summary.AverageSleepMinutes > 0 && summary.AverageSleepMinutes < 360)
                tips.Add(Messages.Health.LowSleep);
            if (summary.AverageSleepQuality > 0 && summary.AverageSleepQuality < 6)
                tips.Add(Messages.Health.LowSleepQuality);
            if (summary.RunsCount < 3)
                tips.Add(Messages.Health.FewerRuns);
            if (summary.TotalDistanceKm < 10 && summary.RunsCount > 0)
                tips.Add(Messages.Health.ShortDistance);
            if (tips.Count == 0)
                tips.Add(Messages.Health.Balanced);

            string message = tips.First();
            return new HealthRecommendationDto { Message = message, Tips = tips };
        }

        private static RunResponseDto MapRun(RunLog r) => new()
        {
            Id = r.Id,
            DistanceKm = r.DistanceKm,
            DurationMinutes = r.DurationMinutes,
            Calories = r.Calories,
            Steps = r.Steps,
            RunDate = r.RunDate
        };

        private static SleepResponseDto MapSleep(SleepLog s) => new()
        {
            Id = s.Id,
            SleepTime = s.SleepTime,
            WakeTime = s.WakeTime,
            DurationMinutes = s.DurationMinutes,
            QualityScore = s.QualityScore
        };
    }
}
