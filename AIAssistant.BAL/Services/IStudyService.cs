using AIAssistant.BAL.DTOs;

namespace AIAssistant.BAL.Services
{
    public interface IStudyService
    {
        Task<StudySessionResponseDto> AddSessionAsync(int userId, StudySessionCreateDto dto);
        Task<List<StudySessionResponseDto>> GetSessionsAsync(int userId, DateTime? from, DateTime? to);
        Task<StudyAnalyticsDto> GetAnalyticsAsync(int userId);
        Task<StudyRecommendationDto> GetRecommendationAsync(int userId);
    }
}
