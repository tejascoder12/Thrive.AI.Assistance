using AIAssistant.BAL.DTOs;

namespace AIAssistant.BAL.Services
{
    public interface IAnalyticsService
    {
        /// <summary><paramref name="period"/> = today | week | month | year.</summary>
        Task<AnalyticsDto> GetAsync(int userId, string period, CancellationToken ct = default);
    }
}
