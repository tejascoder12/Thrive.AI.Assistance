using AIAssistant.BAL.DTOs;

namespace AIAssistant.BAL.Services
{
    public interface IFoodService
    {
        Task<FoodLogResponseDto> LogAsync(int userId, FoodLogCreateDto dto);
        Task<List<FoodLogResponseDto>> GetLogsAsync(int userId, DateTime? from, DateTime? to);
        Task<NutritionSummaryDto> GetSummaryAsync(int userId, int days);
        Task<FoodRecommendationDto> GetRecommendationAsync(int userId);
    }
}
