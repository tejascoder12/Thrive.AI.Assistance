using AIAssistant.BAL.DTOs;

namespace AIAssistant.BAL.Services
{
    public interface IDashboardService
    {
        Task<DashboardDto> GetAsync(int userId);
    }
}
