using AIAssistant.BAL.DTOs;

namespace AIAssistant.BAL.Services
{
    public interface IHealthService
    {
        Task<RunResponseDto> AddRunAsync(int userId, RunCreateDto dto);
        Task<SleepResponseDto> AddSleepAsync(int userId, SleepCreateDto dto);
        Task<List<RunResponseDto>> GetRunsAsync(int userId, DateTime? from, DateTime? to);
        Task<List<SleepResponseDto>> GetSleepsAsync(int userId, DateTime? from, DateTime? to);
        Task<HealthSummaryDto> GetSummaryAsync(int userId, int days);
        Task<HealthRecommendationDto> GetRecommendationAsync(int userId);
    }
}
