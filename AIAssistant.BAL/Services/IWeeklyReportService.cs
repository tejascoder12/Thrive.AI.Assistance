using AIAssistant.BAL.DTOs;

namespace AIAssistant.BAL.Services
{
    public interface IWeeklyReportService
    {
        Task<WeeklyReportDto?> GetLatestAsync(int userId, CancellationToken ct = default);
        Task<List<WeeklyReportListItemDto>> ListAsync(int userId, int limit = 12, CancellationToken ct = default);

        /// <summary>
        /// Generates (or returns the existing) report for the user's current local week.
        /// <paramref name="force"/> regenerates and overwrites the stored report.
        /// </summary>
        Task<WeeklyReportDto> GenerateAsync(int userId, bool force = false, CancellationToken ct = default);

        /// <summary>True when a report already exists for the user's current local week.</summary>
        Task<bool> ExistsForCurrentWeekAsync(int userId, CancellationToken ct = default);
    }
}
