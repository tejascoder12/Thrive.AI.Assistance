using AIAssistant.BAL.DTOs;

namespace AIAssistant.BAL.Services
{
    public interface IFoodCatalogService
    {
        /// <summary>DB-first per-serving nutrition lookup; null when not found.</summary>
        Task<FoodNutrition?> LookupAsync(string name, CancellationToken ct = default);

        Task<PagedResult<FoodItemDto>> SearchAsync(string? query, string? category, int page, int pageSize, CancellationToken ct = default);
        Task<FoodItemDto> GetAsync(int id, CancellationToken ct = default);
        Task<FoodItemDto> CreateAsync(FoodItemCreateDto dto, int userId, CancellationToken ct = default);
        Task<FoodItemDto> UpdateAsync(int id, FoodItemUpdateDto dto, CancellationToken ct = default);
        Task DeleteAsync(int id, CancellationToken ct = default);

        /// <summary>Bulk upsert (insert new, update existing by name). Returns counts.</summary>
        Task<FoodImportResultDto> ImportAsync(IEnumerable<FoodItemCreateDto> items, int userId, CancellationToken ct = default);
    }
}
