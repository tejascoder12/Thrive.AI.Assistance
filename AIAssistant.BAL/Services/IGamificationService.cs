using AIAssistant.BAL.DTOs;

namespace AIAssistant.BAL.Services
{
    public interface IGamificationService
    {
        /// <summary>Streaks, achievements and XP/level, computed from the user's logs.</summary>
        Task<GamificationDto> GetAsync(int userId, CancellationToken ct = default);
    }
}
