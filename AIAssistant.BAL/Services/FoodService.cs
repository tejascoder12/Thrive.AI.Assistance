using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Helpers;
using AIAssistant.BAL.Services.Nutrition;
using AIAssistant.DAL.Data;
using AIAssistant.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace AIAssistant.BAL.Services
{
    public class FoodService : IFoodService
    {
        private readonly AppDbContext _db;
        private readonly IFoodCatalogService _catalog;
        public FoodService(AppDbContext db, IFoodCatalogService catalog)
        {
            _db = db;
            _catalog = catalog;
        }

        public async Task<FoodLogResponseDto> LogAsync(int userId, FoodLogCreateDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.FoodName))
                throw new ServiceException(Messages.Food.FoodNameRequired);

            var name = dto.FoodName.Trim();
            var quantity = Math.Max(1, dto.Quantity);

            // Nutrition precedence (per serving):
            //   1) the production food DB (full macros — most accurate),
            //   2) the hardcoded Indian catalog (calories only),
            //   3) the caller/AI estimate,
            //   4) a generic fallback.
            // LLM calorie guesses never override a recognized food.
            int perServing;
            double protein = 0, carbs = 0, fat = 0, fiber = 0;
            bool isJunk;

            var db = await _catalog.LookupAsync(name);
            if (db.HasValue)
            {
                perServing = db.Value.Calories;
                protein = db.Value.Protein; carbs = db.Value.Carbs;
                fat = db.Value.Fat; fiber = db.Value.Fiber;
                isJunk = db.Value.IsJunk;
            }
            else
            {
                var recognized = NutritionCatalog.TryLookup(name, out var catalog);
                perServing = recognized
                    ? catalog.Calories
                    : (dto.Calories > 0 ? dto.Calories : catalog.Calories);
                isJunk = catalog.IsJunk;
            }

            var entity = new FoodLog
            {
                FoodName = name,
                Quantity = quantity,
                MealType = string.IsNullOrWhiteSpace(dto.MealType) ? "snack" : dto.MealType.ToLowerInvariant(),
                Calories = perServing * quantity,
                Protein = Math.Round(protein * quantity, 1),
                Carbs = Math.Round(carbs * quantity, 1),
                Fat = Math.Round(fat * quantity, 1),
                Fiber = Math.Round(fiber * quantity, 1),
                IsJunk = dto.IsJunk ?? isJunk,
                LoggedAt = dto.LoggedAt.HasValue
                    ? DateTime.SpecifyKind(dto.LoggedAt.Value, DateTimeKind.Utc)
                    : DateTime.UtcNow,
                UserId = userId
            };
            _db.FoodLogs.Add(entity);
            await _db.SaveChangesAsync();
            return Map(entity);
        }

        public async Task<List<FoodLogResponseDto>> GetLogsAsync(int userId, DateTime? from, DateTime? to)
        {
            var q = _db.FoodLogs.AsNoTracking().Where(f => f.UserId == userId);
            if (from.HasValue) q = q.Where(f => f.LoggedAt >= from.Value);
            if (to.HasValue) q = q.Where(f => f.LoggedAt < to.Value);
            var list = await q.OrderByDescending(f => f.LoggedAt).ToListAsync();
            return list.Select(Map).ToList();
        }

        public async Task<NutritionSummaryDto> GetSummaryAsync(int userId, int days)
        {
            if (days <= 0) days = 1;
            var to = DateTime.UtcNow;
            var from = to.AddDays(-days);

            var items = await _db.FoodLogs.AsNoTracking()
                .Where(f => f.UserId == userId && f.LoggedAt >= from && f.LoggedAt <= to)
                .ToListAsync();

            return new NutritionSummaryDto
            {
                From = from,
                To = to,
                TotalCalories = items.Sum(i => i.Calories),
                TotalProtein = Math.Round(items.Sum(i => i.Protein), 1),
                TotalCarbs = Math.Round(items.Sum(i => i.Carbs), 1),
                TotalFat = Math.Round(items.Sum(i => i.Fat), 1),
                TotalFiber = Math.Round(items.Sum(i => i.Fiber), 1),
                JunkCount = items.Count(i => i.IsJunk),
                HealthyCount = items.Count(i => !i.IsJunk),
                CaloriesByMeal = items
                    .GroupBy(i => i.MealType)
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.Calories))
            };
        }

        public async Task<FoodRecommendationDto> GetRecommendationAsync(int userId)
        {
            var summary = await GetSummaryAsync(userId, 7);
            var suggestions = new List<string>();

            if (summary.JunkCount > summary.HealthyCount && summary.JunkCount > 0)
                suggestions.Add(Messages.Food.JunkOverHealthy);
            if (summary.TotalCalories > 0 && summary.TotalCalories / 7 > 2500)
                suggestions.Add(Messages.Food.HighDailyCalories);
            if (!summary.CaloriesByMeal.ContainsKey("breakfast"))
                suggestions.Add(Messages.Food.NoBreakfast);
            if (suggestions.Count == 0)
                suggestions.Add(Messages.Food.Balanced);

            return new FoodRecommendationDto
            {
                Message = suggestions.First(),
                Suggestions = suggestions
            };
        }

        private static FoodLogResponseDto Map(FoodLog f) => new()
        {
            Id = f.Id,
            FoodName = f.FoodName,
            Quantity = f.Quantity,
            MealType = f.MealType,
            Calories = f.Calories,
            Protein = f.Protein,
            Carbs = f.Carbs,
            Fat = f.Fat,
            Fiber = f.Fiber,
            IsJunk = f.IsJunk,
            LoggedAt = f.LoggedAt
        };
    }
}
