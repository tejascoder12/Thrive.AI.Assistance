using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Helpers;
using AIAssistant.DAL.Data;
using AIAssistant.DAL.Model;
using AIAssistant.DAL.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AIAssistant.BAL.Services
{
    public class ActivityService : IActivityService
    {
        private static readonly HashSet<string> ProductiveTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "study", "coding", "reading", "work", "interview"
        };

        private static readonly HashSet<string> DistractingTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "instagram", "social", "tiktok", "youtube", "twitter", "reels"
        };

        private readonly IGenericRepository<ActivityLog> _activities;
        private readonly AppDbContext _db;
        private readonly ClientContext _client;

        public ActivityService(IGenericRepository<ActivityLog> activities, AppDbContext db, ClientContext client)
        {
            _activities = activities;
            _db = db;
            _client = client;
        }

        // Resolve the user's UTC offset: request header first, then stored value.
        private async Task<int> ResolveOffsetAsync(int userId)
        {
            if (_client.TimezoneOffsetMinutes.HasValue) return _client.TimezoneOffsetMinutes.Value;
            return await _db.Users.Where(u => u.Id == userId)
                .Select(u => (int?)u.TimezoneOffsetMinutes).FirstOrDefaultAsync() ?? 0;
        }

        // [utcStart, utcEnd) covering the user's LOCAL day that contains <date>
        // (or local "today" when date is null). Fixes activities logged in the
        // early-morning/late-night local hours falling on the wrong UTC day.
        private static (DateTime utcStart, DateTime utcEnd, DateTime localDay) LocalDayWindow(DateTime? date, int offset)
        {
            var utcRef = (date ?? DateTime.UtcNow).ToUniversalTime();
            var localDay = utcRef.AddMinutes(offset).Date;
            var utcStart = DateTime.SpecifyKind(localDay.AddMinutes(-offset), DateTimeKind.Utc);
            return (utcStart, utcStart.AddDays(1), localDay);
        }

        public async Task<ActivityResponseDto> CreateAsync(int userId, ActivityCreateDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Type))
                throw new ServiceException(Messages.Activity.TypeRequired);

            var entity = new ActivityLog
            {
                Type = dto.Type.Trim().ToLowerInvariant(),
                StartTime = DateTime.SpecifyKind(dto.StartTime, DateTimeKind.Utc),
                EndTime = dto.EndTime.HasValue
                    ? DateTime.SpecifyKind(dto.EndTime.Value, DateTimeKind.Utc)
                    : null,
                Device = dto.Device,
                Notes = dto.Notes,
                UserId = userId
            };
            entity.DurationMinutes = entity.EndTime.HasValue
                ? Math.Max(0, (int)(entity.EndTime.Value - entity.StartTime).TotalMinutes)
                : 0;

            await _activities.AddAsync(entity);
            await _activities.SaveChangesAsync();

            return Map(entity);
        }

        public async Task<DailyActivityDto> GetDailyAsync(int userId, DateTime? date)
        {
            var offset = await ResolveOffsetAsync(userId);
            var (utcStart, utcEnd, localDay) = LocalDayWindow(date, offset);

            var items = await _db.ActivityLogs
                .Where(a => a.UserId == userId && a.StartTime >= utcStart && a.StartTime < utcEnd)
                .OrderBy(a => a.StartTime)
                .ToListAsync();

            return new DailyActivityDto
            {
                Date = localDay,
                TotalMinutes = items.Sum(i => i.DurationMinutes),
                ByType = items.GroupBy(i => i.Type)
                    .Select(g => new ActivityTypeTotalDto
                    {
                        Type = g.Key,
                        TotalMinutes = g.Sum(x => x.DurationMinutes),
                        Count = g.Count()
                    }).ToList(),
                Activities = items.Select(Map).ToList()
            };
        }

        public async Task<WeeklyActivityDto> GetWeeklyAsync(int userId, DateTime? weekStart)
        {
            var offset = await ResolveOffsetAsync(userId);
            var localRef = (weekStart ?? DateTime.UtcNow).ToUniversalTime().AddMinutes(offset);
            var localWeekStart = StartOfWeek(localRef);
            var utcStart = DateTime.SpecifyKind(localWeekStart.AddMinutes(-offset), DateTimeKind.Utc);
            var utcEnd = utcStart.AddDays(7);

            var items = await _db.ActivityLogs
                .Where(a => a.UserId == userId && a.StartTime >= utcStart && a.StartTime < utcEnd)
                .ToListAsync();

            // Group by the user's LOCAL calendar day.
            var byDay = Enumerable.Range(0, 7)
                .Select(dayOffset =>
                {
                    var d = localWeekStart.AddDays(dayOffset);
                    var total = items
                        .Where(i => i.StartTime.AddMinutes(offset).Date == d.Date)
                        .Sum(i => i.DurationMinutes);
                    return new DailyTotalDto { Date = d, TotalMinutes = total };
                }).ToList();

            return new WeeklyActivityDto
            {
                WeekStart = localWeekStart,
                WeekEnd = utcEnd.AddTicks(-1),
                TotalMinutes = items.Sum(i => i.DurationMinutes),
                ByType = items.GroupBy(i => i.Type)
                    .Select(g => new ActivityTypeTotalDto
                    {
                        Type = g.Key,
                        TotalMinutes = g.Sum(x => x.DurationMinutes),
                        Count = g.Count()
                    }).ToList(),
                ByDay = byDay
            };
        }

        public async Task<ProductivityScoreDto> GetProductivityScoreAsync(int userId, DateTime? date)
        {
            var offset = await ResolveOffsetAsync(userId);
            var (day, nextDay, localDay) = LocalDayWindow(date, offset);

            var activities = await _db.ActivityLogs
                .Where(a => a.UserId == userId && a.StartTime >= day && a.StartTime < nextDay)
                .ToListAsync();

            var studyMinutes = await _db.StudyLogs
                .Where(s => s.UserId == userId && s.SessionStart >= day && s.SessionStart < nextDay)
                .SumAsync(s => (int?)s.DurationMinutes) ?? 0;

            var runMinutes = await _db.RunLogs
                .Where(r => r.UserId == userId && r.RunDate >= day && r.RunDate < nextDay)
                .SumAsync(r => (int?)r.DurationMinutes) ?? 0;

            var sleepMinutes = await _db.SleepLogs
                .Where(s => s.UserId == userId && s.SleepTime >= day.AddDays(-1) && s.WakeTime <= nextDay)
                .SumAsync(s => (int?)s.DurationMinutes) ?? 0;

            var distractingMinutes = activities
                .Where(a => DistractingTypes.Contains(a.Type))
                .Sum(a => a.DurationMinutes);

            studyMinutes += activities
                .Where(a => ProductiveTypes.Contains(a.Type))
                .Sum(a => a.DurationMinutes);

            var score = ComputeScore(studyMinutes, runMinutes, sleepMinutes, distractingMinutes);

            return new ProductivityScoreDto
            {
                Date = day,
                Score = score,
                StudyMinutes = studyMinutes,
                RunMinutes = runMinutes,
                SleepMinutes = sleepMinutes,
                DistractingMinutes = distractingMinutes,
                Verdict = Verdict(score)
            };
        }

        // Score weights: study contributes most, sleep/run support, distractions penalize.
        internal static int ComputeScore(int studyMin, int runMin, int sleepMin, int distractMin)
        {
            double studyScore = Math.Min(studyMin / 240.0, 1.0) * 50;        // 4h study = full marks
            double runScore = Math.Min(runMin / 30.0, 1.0) * 15;              // 30min run = full
            double sleepScore = sleepMin >= 420 && sleepMin <= 540 ? 25       // 7-9h sweet spot
                              : Math.Max(0, 25 - Math.Abs(sleepMin - 480) / 30.0 * 5);
            double distractPenalty = Math.Min(distractMin / 60.0, 2.0) * 15;  // 2h distractions = -30
            double bonus = 10;                                                 // baseline

            return Math.Clamp((int)Math.Round(studyScore + runScore + sleepScore + bonus - distractPenalty), 0, 100);
        }

        private static string Verdict(int score) => score switch
        {
            >= 80 => Messages.Productivity.Excellent,
            >= 60 => Messages.Productivity.Solid,
            >= 40 => Messages.Productivity.Mixed,
            _ => Messages.Productivity.Tough
        };

        private static DateTime StartOfWeek(DateTime d)
        {
            int diff = (7 + (d.DayOfWeek - DayOfWeek.Monday)) % 7;
            return d.Date.AddDays(-diff);
        }

        private static ActivityResponseDto Map(ActivityLog a) => new()
        {
            Id = a.Id,
            Type = a.Type,
            StartTime = a.StartTime,
            EndTime = a.EndTime,
            DurationMinutes = a.DurationMinutes,
            Device = a.Device,
            Notes = a.Notes
        };
    }
}
