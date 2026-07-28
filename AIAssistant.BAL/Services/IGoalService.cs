using AIAssistant.BAL.DTOs;

namespace AIAssistant.BAL.Services
{
    public interface IGoalService
    {
        Task<GoalResponseDto> CreateAsync(int userId, GoalCreateDto dto, CancellationToken ct = default);
        Task<GoalResponseDto> UpdateAsync(int userId, int id, GoalUpdateDto dto, CancellationToken ct = default);
        Task DeleteAsync(int userId, int id, CancellationToken ct = default);
        Task<List<GoalResponseDto>> GetAllAsync(int userId, bool activeOnly = true, CancellationToken ct = default);

        /// <summary>Current-period actuals vs target for every active goal.</summary>
        Task<List<GoalProgressDto>> GetProgressAsync(int userId, CancellationToken ct = default);
    }
}
