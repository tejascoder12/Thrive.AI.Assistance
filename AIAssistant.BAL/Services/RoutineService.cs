using System.Globalization;
using System.Text.Json;
using AIAssistant.BAL.DTOs;
using AIAssistant.DAL.Data;
using AIAssistant.DAL.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AIAssistant.BAL.Services
{
    /// <summary>
    /// Turns an AI-generated daily routine into scheduled Reminders so the user is
    /// notified through the day. The existing ReminderTriggerHostedService delivers
    /// them via FCM at each item's local time.
    /// </summary>
    public class RoutineService : IRoutineService
    {
        private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);
        private const string RoutineCategoryPrefix = "routine";

        private readonly AppDbContext _db;
        private readonly ILogger<RoutineService> _log;

        public RoutineService(AppDbContext db, ILogger<RoutineService> log)
        {
            _db = db;
            _log = log;
        }

        public async Task<int> SaveAndScheduleAsync(int userId, string goal, IEnumerable<RoutineItemDto> items, int tzOffsetMinutes, CancellationToken ct = default)
        {
            var list = Normalize(items);
            if (list.Count == 0) return 0;

            // Replace any existing active routine.
            var existing = await _db.DailyRoutines
                .Where(r => r.UserId == userId && r.IsActive)
                .ToListAsync(ct);
            foreach (var r in existing) r.IsActive = false;

            var routine = new DailyRoutine
            {
                UserId = userId,
                Goal = goal.Length > 300 ? goal[..300] : goal,
                ItemsJson = JsonSerializer.Serialize(list, JsonOpts),
                IsActive = true,
            };
            _db.DailyRoutines.Add(routine);
            await _db.SaveChangesAsync(ct);

            var created = await MaterializeAsync(routine, tzOffsetMinutes, includePastToday: false, ct);
            return created;
        }

        public async Task<RoutineDto?> GetActiveAsync(int userId, CancellationToken ct = default)
        {
            var r = await _db.DailyRoutines.AsNoTracking()
                .Where(x => x.UserId == userId && x.IsActive)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync(ct);
            return r == null ? null : Map(r);
        }

        public async Task DeactivateAsync(int userId, CancellationToken ct = default)
        {
            var active = await _db.DailyRoutines
                .Where(r => r.UserId == userId && r.IsActive)
                .ToListAsync(ct);
            foreach (var r in active) r.IsActive = false;
            await _db.SaveChangesAsync(ct);
        }

        public async Task MaterializeDueRoutinesAsync(CancellationToken ct = default)
        {
            var routines = await _db.DailyRoutines
                .Where(r => r.IsActive)
                .Join(_db.Users, r => r.UserId, u => u.Id, (r, u) => new { Routine = r, u.TimezoneOffsetMinutes })
                .ToListAsync(ct);

            foreach (var pair in routines)
            {
                if (ct.IsCancellationRequested) break;
                var offset = pair.TimezoneOffsetMinutes;
                var localToday = DateTime.SpecifyKind(DateTime.UtcNow.AddMinutes(offset).Date, DateTimeKind.Utc);
                if (pair.Routine.LastMaterializedDate == localToday) continue;

                try
                {
                    await MaterializeAsync(pair.Routine, offset, includePastToday: false, ct);
                }
                catch (Exception ex)
                {
                    _log.LogWarning(ex, "Failed to materialize routine {Id} for user {UserId}", pair.Routine.Id, pair.Routine.UserId);
                }
            }
        }

        /// <summary>
        /// Creates reminders for the routine's items for the user's local "today".
        /// Skips items whose time already passed (unless includePastToday), and
        /// avoids duplicates by checking existing routine reminders for the day.
        /// </summary>
        private async Task<int> MaterializeAsync(DailyRoutine routine, int offset, bool includePastToday, CancellationToken ct)
        {
            var items = Deserialize(routine.ItemsJson);
            if (items.Count == 0) return 0;

            var nowUtc = DateTime.UtcNow;
            var localNow = nowUtc.AddMinutes(offset);
            var localMidnight = localNow.Date;
            var dayStartUtc = DateTime.SpecifyKind(localMidnight.AddMinutes(-offset), DateTimeKind.Utc);
            var dayEndUtc = dayStartUtc.AddDays(1);

            // Existing routine reminders for today (avoid duplicates on re-run).
            var existingTitles = await _db.Reminders
                .Where(r => r.UserId == routine.UserId
                    && r.Category == RoutineCategoryPrefix
                    && r.RemindAt >= dayStartUtc && r.RemindAt < dayEndUtc)
                .Select(r => r.Title)
                .ToListAsync(ct);
            var existingSet = new HashSet<string>(existingTitles, StringComparer.OrdinalIgnoreCase);

            var created = 0;
            foreach (var item in items)
            {
                if (!TryParseLocalTime(item.Time, localMidnight, out var localItem)) continue;
                var remindAtUtc = DateTime.SpecifyKind(localItem.AddMinutes(-offset), DateTimeKind.Utc);

                if (!includePastToday && remindAtUtc <= nowUtc) continue;
                if (existingSet.Contains(item.Title)) continue;

                _db.Reminders.Add(new Reminder
                {
                    UserId = routine.UserId,
                    Title = item.Title,
                    Description = string.IsNullOrWhiteSpace(item.Description)
                        ? $"{item.Category} • from your daily routine"
                        : item.Description,
                    RemindAt = remindAtUtc,
                    Category = RoutineCategoryPrefix,
                });
                created++;
            }

            routine.LastMaterializedDate = DateTime.SpecifyKind(localMidnight, DateTimeKind.Utc);
            await _db.SaveChangesAsync(ct);
            if (created > 0)
                _log.LogInformation("Materialized {N} routine reminder(s) for user {UserId}", created, routine.UserId);
            return created;
        }

        private static List<RoutineItemDto> Normalize(IEnumerable<RoutineItemDto> items)
        {
            var result = new List<RoutineItemDto>();
            foreach (var i in items)
            {
                if (string.IsNullOrWhiteSpace(i.Title)) continue;
                if (!TryParseLocalTime(i.Time, DateTime.Today, out _)) continue;
                result.Add(new RoutineItemDto
                {
                    Time = i.Time.Trim(),
                    Title = i.Title.Trim().Length > 200 ? i.Title.Trim()[..200] : i.Title.Trim(),
                    Category = string.IsNullOrWhiteSpace(i.Category) ? "general" : i.Category.Trim().ToLowerInvariant(),
                    Description = i.Description,
                });
            }
            // Keep at most 12 items, ordered by time.
            return result
                .OrderBy(i => i.Time)
                .Take(12)
                .ToList();
        }

        private static bool TryParseLocalTime(string hhmm, DateTime localDate, out DateTime result)
        {
            result = default;
            if (string.IsNullOrWhiteSpace(hhmm)) return false;
            var formats = new[] { "HH:mm", "H:mm", "h:mm tt", "h tt", "HH", "H" };
            if (DateTime.TryParseExact(hhmm.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var t))
            {
                result = localDate.Date.AddHours(t.Hour).AddMinutes(t.Minute);
                return true;
            }
            return false;
        }

        private static List<RoutineItemDto> Deserialize(string json)
        {
            try { return JsonSerializer.Deserialize<List<RoutineItemDto>>(json, JsonOpts) ?? new(); }
            catch { return new List<RoutineItemDto>(); }
        }

        private static RoutineDto Map(DailyRoutine r) => new()
        {
            Id = r.Id,
            Goal = r.Goal,
            Items = Deserialize(r.ItemsJson),
            IsActive = r.IsActive,
            CreatedAt = r.CreatedAt,
        };
    }
}
