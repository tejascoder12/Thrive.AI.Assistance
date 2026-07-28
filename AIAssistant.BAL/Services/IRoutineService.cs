using AIAssistant.BAL.DTOs;

namespace AIAssistant.BAL.Services
{
    public interface IRoutineService
    {
        /// <summary>
        /// Saves (replacing any existing) the user's active daily routine and
        /// schedules reminders for the rest of today. Returns how many reminders
        /// were created now.
        /// </summary>
        Task<int> SaveAndScheduleAsync(int userId, string goal, IEnumerable<RoutineItemDto> items, int tzOffsetMinutes, CancellationToken ct = default);

        /// <summary>Active routine for the user, or null.</summary>
        Task<RoutineDto?> GetActiveAsync(int userId, CancellationToken ct = default);

        Task DeactivateAsync(int userId, CancellationToken ct = default);

        /// <summary>
        /// Background entry point: for each active routine whose items haven't been
        /// created for the user's local "today" yet, create that day's reminders.
        /// </summary>
        Task MaterializeDueRoutinesAsync(CancellationToken ct = default);
    }
}
