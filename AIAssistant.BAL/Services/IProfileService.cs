using AIAssistant.BAL.DTOs;

namespace AIAssistant.BAL.Services
{
    public interface IProfileService
    {
        Task<ProfileDto> GetAsync(int userId, CancellationToken ct = default);

        /// <summary>Partial update — only non-null fields are applied.</summary>
        Task<ProfileDto> UpdateAsync(int userId, ProfileUpdateDto dto, CancellationToken ct = default);
    }
}
