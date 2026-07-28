using AIAssistant.BAL.DTOs;

namespace AIAssistant.BAL.Services
{
    public interface IAssistantService
    {
        Task<AssistantResultDto> ChatAsync(int userId, AssistantChatDto dto, CancellationToken ct = default);
        Task<AssistantStatusDto> StatusAsync(CancellationToken ct = default);
        Task<List<AssistantMessageDto>> GetHistoryAsync(int userId, int limit = 50, CancellationToken ct = default);
        Task ClearHistoryAsync(int userId, CancellationToken ct = default);
    }
}
