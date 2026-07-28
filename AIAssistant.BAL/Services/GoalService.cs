using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Helpers;
using AIAssistant.DAL.Data;
using AIAssistant.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace AIAssistant.BAL.Services
{
    public class GoalService : IGoalService
    {
        private static readonly HashSet<string> Categories =
            new(StringComparer.OrdinalIgnoreCase)
            { "study", "run", "walk", "exercise", "sleep", "water", "food", "calories", "weight", "custom" };

        private static readonly HashSet<string> WalkTypes = new(StringComparer.OrdinalIgnoreCase)
            { "walk", "walking", "hike", "hiking", "trek", "trekking" };

        private static readonly HashSet<string> ExerciseTypes = new(StringComparer.OrdinalIgnoreCase)
            { "gym", "weights", "workout", "cycle", "cycling", "bike", "swim", "swimming",
              "yoga", "hiit", "dance", "dancing", "football", "soccer", "cricket",
              "basketball", "tennis", "badminton", "climb", "climbing", "skip", "skipping" };

        private readonly AppDbContext _db;
        private readonly ClientContext _client;

        public GoalService(AppDbContext db, ClientContext client)
        {
            _db = db;
            _client = client;
        }

        public async Task<GoalResponseDto> CreateAsync(int userId, GoalCreateDto dto, CancellationToken ct = default)
        {
            var category = Categories.Contains(dto.Category) ? dto.Category.ToLowerInvariant() : "custom";
            var period = dto.Period.Equals("weekly", StringComparison.OrdinalIgnoreCase) ? "weekly" : "daily";

            if (dto.TargetValue <= 0)
                throw new ServiceException(Messages.Common.InvalidInput);

            // One active goal per category: replace rather than stack duplicates.
            var existing = await _db.UserGoals.FirstOrDefaultAsync(
                g => g.UserId == userId && g.IsActive && g.Category == category, ct);
            if (existing != null) existing.IsActive = false;

            var entity = new UserGoal
            {
                UserId = userId,
                Category = category,
                TargetValue = dto.TargetValue,
                Unit = dto.Unit.ToLowerInvariant(),
                Period = period,
                Description = dto.Description,
            };
            _db.UserGoals.Add(entity);
            await _db.SaveChangesAsync(ct);
            return Map(entity);
        }

        public async Task<GoalResponseDto> UpdateAsync(int userId, int id, GoalUpdateDto dto, CancellationToken ct = default)
        {
            var entity = await _db.UserGoals.FirstOrDefaultAsync(g => g.Id == id && g.UserId == userId, ct)
                ?? throw new ServiceException(Messages.Common.NotFound, 404);

            if (dto.TargetValue.HasValue && dto.TargetValue.Value > 0) entity.TargetValue = dto.TargetValue.Value;
            if (!string.IsNullOrWhiteSpace(dto.Unit)) entity.Unit = dto.Unit.ToLowerInvariant();
            if (!string.IsNullOrWhiteSpace(dto.Period))
                entity.Period = dto.Period.Equals("weekly", StringComparison.OrdinalIgnoreCase) ? "weekly" : "daily";
            if (dto.Description != null) entity.Description = dto.Description;
            if (dto.IsActive.HasValue) entity.IsActive = dto.IsActive.Value;

            await _db.SaveChangesAsync(ct);
            return Map(entity);
        }

        public async Task DeleteAsync(int userId, int id, CancellationToken ct = default)
        {
            var entity = await _db.UserGoals.FirstOrDefaultAsync(g => g.Id == id && g.UserId == userId, ct)
                ?? throw new ServiceException(Messages.Common.NotFound, 404);
            _db.UserGoals.Remove(entity);
            await _db.SaveChangesAsync(ct);
        }

        public async Task<List<GoalResponseDto>> GetAllAsync(int userId, bool activeOnly = true, CancellationToken ct = default)
        {
            var q = _db.UserGoals.AsNoTracking().Where(g => g.UserId == userId);
            if (activeOnly) q = q.Where(g => g.IsActive);
            var list = await q.OrderBy(g => g.Category).ToListAsync(ct);
            return list.Select(Map).ToList();
        }

        public async Task<List<GoalProgressDto>> GetProgressAsync(int userId, CancellationToken ct = default)
        {
            var goals = await _db.UserGoals.AsNoTracking()
                .Where(g => g.UserId == userId && g.IsActive)
                .ToListAsync(ct);
            if (goals.Count == 0) return new List<GoalProgressDto>();

            var offset = _client.TimezoneOffsetMinutes
                ?? await _db.Users.Where(u => u.Id == userId)
                    .Select(u => (int?)u.TimezoneOffsetMinutes).FirstOrDefaultAsync(ct)
                ?? 0;

            var result = new List<GoalProgressDto>();
            foreach (var g in goals)
            {
                var current = await ComputeCurrentAsync(userId, g, offset, ct);
                var target = NormalizeTarget(g);
                result.Add(new GoalProgressDto
                {
                    GoalId = g.Id,
                    Category = g.Category,
                    TargetValue = g.TargetValue,
                    Unit = g.Unit,
                    Period = g.Period,
                    Description = g.Description,
                    CurrentValue = Math.Round(current, 2),
                    PercentComplete = PercentFor(g, current, target),
                });
            }
            return result;
        }

        /// <summary>Target expressed in the same unit as ComputeCurrentAsync's result.</summary>
        private static double NormalizeTarget(UserGoal g) =>
            g.Unit == "hours" ? g.TargetValue * 60 : g.TargetValue;

        private async Task<double> ComputeCurrentAsync(int userId, UserGoal g, int offset, CancellationToken ct)
        {
            // Period window in UTC, anchored to the user's local day/week.
            var localNow = DateTime.UtcNow.AddMinutes(offset);
            DateTime startLocal = g.Period == "weekly"
                ? localNow.Date.AddDays(-(((int)localNow.DayOfWeek + 6) % 7))
                : localNow.Date;
            var utcStart = startLocal.AddMinutes(-offset);
            var utcNow = DateTime.UtcNow;

            switch (g.Category)
            {
                case "study": // minutes (or hours normalized to minutes)
                    return await _db.StudyLogs
                        .Where(s => s.UserId == userId && s.SessionStart >= utcStart && s.SessionStart <= utcNow)
                        .SumAsync(s => (int?)s.DurationMinutes, ct) ?? 0;

                case "run": // km
                    return await _db.RunLogs
                        .Where(r => r.UserId == userId && r.RunDate >= utcStart && r.RunDate <= utcNow)
                        .SumAsync(r => (double?)r.DistanceKm, ct) ?? 0;

                case "sleep": // minutes (or hours normalized)
                    return await _db.SleepLogs
                        .Where(s => s.UserId == userId && s.WakeTime >= utcStart && s.WakeTime <= utcNow)
                        .SumAsync(s => (int?)s.DurationMinutes, ct) ?? 0;

                case "water": // glasses = water food-log entries
                    return await _db.FoodLogs
                        .CountAsync(f => f.UserId == userId
                            && f.LoggedAt >= utcStart && f.LoggedAt <= utcNow
                            && f.FoodName.ToLower().Contains("water"), ct);

                case "food":
                case "calories": // calories consumed
                    return await _db.FoodLogs
                        .Where(f => f.UserId == userId && f.LoggedAt >= utcStart && f.LoggedAt <= utcNow)
                        .SumAsync(f => (int?)f.Calories, ct) ?? 0;

                case "walk": // km walked (activity logs of walking type)
                    var walkActs = await _db.ActivityLogs
                        .Where(a => a.UserId == userId && a.StartTime >= utcStart && a.StartTime <= utcNow
                            && WalkTypes.Contains(a.Type))
                        .SumAsync(a => (int?)a.DurationMinutes, ct) ?? 0;
                    return g.Unit == "km" ? Math.Round(walkActs / 12.0, 2) : walkActs; // ~5 km/h ≈ 12 min/km

                case "exercise": // minutes of workout (activities + runs)
                    var exMin = await _db.ActivityLogs
                        .Where(a => a.UserId == userId && a.StartTime >= utcStart && a.StartTime <= utcNow
                            && ExerciseTypes.Contains(a.Type))
                        .SumAsync(a => (int?)a.DurationMinutes, ct) ?? 0;
                    var runMin = await _db.RunLogs
                        .Where(r => r.UserId == userId && r.RunDate >= utcStart && r.RunDate <= utcNow)
                        .SumAsync(r => (int?)r.DurationMinutes, ct) ?? 0;
                    return exMin + runMin;

                case "weight": // current body weight (kg) toward target
                    var latest = await _db.WeightLogs
                        .Where(w => w.UserId == userId)
                        .OrderByDescending(w => w.LoggedAt)
                        .Select(w => (double?)w.WeightKg)
                        .FirstOrDefaultAsync(ct);
                    return latest ?? await _db.Users.Where(u => u.Id == userId)
                        .Select(u => u.WeightKg ?? 0).FirstOrDefaultAsync(ct);

                default:
                    return 0;
            }
        }

        /// <summary>
        /// Weight goals are directional (reach a target), so percent is proximity-based
        /// rather than accumulation-based. Other categories use current/target.
        /// </summary>
        private static int PercentFor(UserGoal g, double current, double target)
        {
            if (target <= 0) return 0;
            if (!g.Category.Equals("weight", StringComparison.OrdinalIgnoreCase))
                return (int)Math.Clamp(current / target * 100, 0, 100);

            // Weight: 100% when at/under (loss) or within 0.5 kg; degrade with distance.
            var diff = Math.Abs(current - target);
            if (diff <= 0.5) return 100;
            return (int)Math.Clamp(100 - diff / target * 100 * 3, 0, 99);
        }

        private static GoalResponseDto Map(UserGoal g) => new()
        {
            Id = g.Id,
            Category = g.Category,
            TargetValue = g.TargetValue,
            Unit = g.Unit,
            Period = g.Period,
            Description = g.Description,
            IsActive = g.IsActive,
            CreatedAt = g.CreatedAt,
        };
    }
}
