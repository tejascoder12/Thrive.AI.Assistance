using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Helpers;
using AIAssistant.DAL.Data;
using AIAssistant.DAL.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AIAssistant.BAL.Services
{
    /// <summary>
    /// The production food database service: DB-first nutrition lookup for logging,
    /// plus admin CRUD + paginated search. Falls through to the hardcoded catalog
    /// and AI estimates only when a food isn't in the DB (handled by FoodService).
    /// </summary>
    public class FoodCatalogService : IFoodCatalogService
    {
        private readonly AppDbContext _db;
        private readonly ILogger<FoodCatalogService> _log;

        public FoodCatalogService(AppDbContext db, ILogger<FoodCatalogService> log)
        {
            _db = db;
            _log = log;
        }

        public async Task<FoodNutrition?> LookupAsync(string name, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            var key = name.Trim().ToLowerInvariant();

            // 1) exact (indexed, fastest)
            var exact = await _db.FoodItems.AsNoTracking().FirstOrDefaultAsync(f => f.Name == key, ct);
            if (exact != null) return ToNutrition(exact);

            // 2) the user's text contains a known food name (prefer the longest match,
            //    e.g. "chicken biryani plate" → "chicken biryani" over "chicken")
            var contains = await _db.FoodItems.AsNoTracking()
                .Where(f => EF.Functions.ILike(key, "%" + f.Name + "%"))
                .OrderByDescending(f => f.Name.Length)
                .FirstOrDefaultAsync(ct);
            if (contains != null) return ToNutrition(contains);

            return null;
        }

        public async Task<PagedResult<FoodItemDto>> SearchAsync(string? query, string? category, int page, int pageSize, CancellationToken ct = default)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var q = _db.FoodItems.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(query))
            {
                var term = query.Trim();
                q = q.Where(f => EF.Functions.ILike(f.Name, "%" + term + "%")
                              || (f.DisplayName != null && EF.Functions.ILike(f.DisplayName, "%" + term + "%")));
            }
            if (!string.IsNullOrWhiteSpace(category))
                q = q.Where(f => f.Category == category.Trim().ToLowerInvariant());

            var total = await q.CountAsync(ct);
            var items = await q.OrderBy(f => f.Name)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(f => Map(f))
                .ToListAsync(ct);

            return new PagedResult<FoodItemDto> { Items = items, Total = total, Page = page, PageSize = pageSize };
        }

        public async Task<FoodItemDto> GetAsync(int id, CancellationToken ct = default)
        {
            var f = await _db.FoodItems.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new ServiceException(Messages.Common.NotFound, 404);
            return Map(f);
        }

        public async Task<FoodItemDto> CreateAsync(FoodItemCreateDto dto, int userId, CancellationToken ct = default)
        {
            var name = dto.Name.Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(name))
                throw new ServiceException(Messages.Food.FoodNameRequired);
            if (await _db.FoodItems.AnyAsync(f => f.Name == name, ct))
                throw new ServiceException($"'{name}' already exists in the food database.", 409);

            var entity = new FoodItem
            {
                Name = name,
                DisplayName = string.IsNullOrWhiteSpace(dto.DisplayName) ? name : dto.DisplayName.Trim(),
                Calories = dto.Calories,
                Protein = dto.Protein,
                Carbs = dto.Carbs,
                Fat = dto.Fat,
                Fiber = dto.Fiber,
                ServingSize = string.IsNullOrWhiteSpace(dto.ServingSize) ? "1 serving" : dto.ServingSize.Trim(),
                IsJunk = dto.IsJunk,
                Category = dto.Category?.Trim().ToLowerInvariant(),
                IsSystem = false,
                CreatedByUserId = userId,
            };
            _db.FoodItems.Add(entity);
            await _db.SaveChangesAsync(ct);
            _log.LogInformation("Food item '{Name}' created by user {UserId}", name, userId);
            return Map(entity);
        }

        public async Task<FoodItemDto> UpdateAsync(int id, FoodItemUpdateDto dto, CancellationToken ct = default)
        {
            var f = await _db.FoodItems.FirstOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new ServiceException(Messages.Common.NotFound, 404);

            if (dto.DisplayName != null) f.DisplayName = dto.DisplayName.Trim();
            if (dto.Calories.HasValue) f.Calories = dto.Calories.Value;
            if (dto.Protein.HasValue) f.Protein = dto.Protein.Value;
            if (dto.Carbs.HasValue) f.Carbs = dto.Carbs.Value;
            if (dto.Fat.HasValue) f.Fat = dto.Fat.Value;
            if (dto.Fiber.HasValue) f.Fiber = dto.Fiber.Value;
            if (!string.IsNullOrWhiteSpace(dto.ServingSize)) f.ServingSize = dto.ServingSize.Trim();
            if (dto.IsJunk.HasValue) f.IsJunk = dto.IsJunk.Value;
            if (dto.Category != null) f.Category = dto.Category.Trim().ToLowerInvariant();
            f.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync(ct);
            return Map(f);
        }

        public async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            var f = await _db.FoodItems.FirstOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new ServiceException(Messages.Common.NotFound, 404);
            _db.FoodItems.Remove(f);
            await _db.SaveChangesAsync(ct);
        }

        public async Task<FoodImportResultDto> ImportAsync(IEnumerable<FoodItemCreateDto> items, int userId, CancellationToken ct = default)
        {
            var result = new FoodImportResultDto();
            // Normalize + de-dupe the incoming batch by name (last wins).
            var byName = new Dictionary<string, FoodItemCreateDto>(StringComparer.OrdinalIgnoreCase);
            foreach (var i in items)
            {
                if (string.IsNullOrWhiteSpace(i.Name)) { result.Skipped++; continue; }
                byName[i.Name.Trim().ToLowerInvariant()] = i;
            }
            result.Total = byName.Count + result.Skipped;

            var names = byName.Keys.ToList();
            var existing = await _db.FoodItems.Where(f => names.Contains(f.Name)).ToDictionaryAsync(f => f.Name, ct);

            foreach (var (name, dto) in byName)
            {
                if (existing.TryGetValue(name, out var e))
                {
                    e.Calories = dto.Calories; e.Protein = dto.Protein; e.Carbs = dto.Carbs;
                    e.Fat = dto.Fat; e.Fiber = dto.Fiber;
                    if (!string.IsNullOrWhiteSpace(dto.ServingSize)) e.ServingSize = dto.ServingSize.Trim();
                    if (!string.IsNullOrWhiteSpace(dto.DisplayName)) e.DisplayName = dto.DisplayName.Trim();
                    if (!string.IsNullOrWhiteSpace(dto.Category)) e.Category = dto.Category.Trim().ToLowerInvariant();
                    e.IsJunk = dto.IsJunk;
                    e.UpdatedAt = DateTime.UtcNow;
                    result.Updated++;
                }
                else
                {
                    _db.FoodItems.Add(new FoodItem
                    {
                        Name = name,
                        DisplayName = string.IsNullOrWhiteSpace(dto.DisplayName) ? name : dto.DisplayName.Trim(),
                        Calories = dto.Calories, Protein = dto.Protein, Carbs = dto.Carbs,
                        Fat = dto.Fat, Fiber = dto.Fiber,
                        ServingSize = string.IsNullOrWhiteSpace(dto.ServingSize) ? "1 serving" : dto.ServingSize.Trim(),
                        IsJunk = dto.IsJunk,
                        Category = dto.Category?.Trim().ToLowerInvariant(),
                        IsSystem = false, CreatedByUserId = userId,
                    });
                    result.Inserted++;
                }
            }

            await _db.SaveChangesAsync(ct);
            _log.LogInformation("Food import by user {UserId}: +{Ins} ~{Upd} (skipped {Skip})",
                userId, result.Inserted, result.Updated, result.Skipped);
            return result;
        }

        private static FoodNutrition ToNutrition(FoodItem f) =>
            new(f.Calories, f.Protein, f.Carbs, f.Fat, f.Fiber, f.IsJunk, f.Name);

        private static FoodItemDto Map(FoodItem f) => new()
        {
            Id = f.Id,
            Name = f.Name,
            DisplayName = f.DisplayName,
            Calories = f.Calories,
            Protein = f.Protein,
            Carbs = f.Carbs,
            Fat = f.Fat,
            Fiber = f.Fiber,
            ServingSize = f.ServingSize,
            IsJunk = f.IsJunk,
            Category = f.Category,
            IsSystem = f.IsSystem,
        };
    }
}
