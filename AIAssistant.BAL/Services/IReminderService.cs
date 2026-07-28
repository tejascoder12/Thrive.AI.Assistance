using AIAssistant.BAL.DTOs;

namespace AIAssistant.BAL.Services
{
    public interface IReminderService
    {
        Task<ReminderResponseDto> CreateAsync(int userId, ReminderCreateDto dto);
        Task<ReminderResponseDto> UpdateAsync(int userId, int id, ReminderUpdateDto dto);
        Task DeleteAsync(int userId, int id);
        Task<List<ReminderResponseDto>> GetPendingAsync(int userId);
        Task<List<ReminderResponseDto>> GetAllAsync(int userId);
        Task<List<ReminderResponseDto>> TriggerDueAsync(int userId);
        Task<ReminderResponseDto> TriggerByIdAsync(int userId, int id);
    }
}
