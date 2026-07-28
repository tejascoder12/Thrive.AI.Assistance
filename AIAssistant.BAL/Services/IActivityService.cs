using AIAssistant.BAL.DTOs;

namespace AIAssistant.BAL.Services
{
    public interface IActivityService
    {
        Task<ActivityResponseDto> CreateAsync(int userId, ActivityCreateDto dto);
        Task<DailyActivityDto> GetDailyAsync(int userId, DateTime? date);
        Task<WeeklyActivityDto> GetWeeklyAsync(int userId, DateTime? weekStart);
        Task<ProductivityScoreDto> GetProductivityScoreAsync(int userId, DateTime? date);
    }
}
