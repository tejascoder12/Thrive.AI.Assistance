using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Helpers;
using AIAssistant.DAL.Data;
using AIAssistant.DAL.Model;
using AIAssistant.DAL.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AIAssistant.BAL.Services
{
    public class StudyService : IStudyService
    {
        private readonly IGenericRepository<StudyLog> _repo;
        private readonly AppDbContext _db;

        public StudyService(IGenericRepository<StudyLog> repo, AppDbContext db)
        {
            _repo = repo;
            _db = db;
        }

        public async Task<StudySessionResponseDto> AddSessionAsync(int userId, StudySessionCreateDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Subject))
                throw new ServiceException(Messages.Study.SubjectRequired);

            var start = dto.SessionStart.HasValue
                ? DateTime.SpecifyKind(dto.SessionStart.Value, DateTimeKind.Utc)
                : DateTime.UtcNow;

            DateTime? end = dto.SessionEnd.HasValue
                ? DateTime.SpecifyKind(dto.SessionEnd.Value, DateTimeKind.Utc)
                : null;

            int duration;
            if (dto.DurationMinutes.HasValue && dto.DurationMinutes.Value > 0)
            {
                duration = dto.DurationMinutes.Value;
                end ??= start.AddMinutes(duration);
            }
            else if (end.HasValue)
            {
                duration = Math.Max(0, (int)(end.Value - start).TotalMinutes);
            }
            else
            {
                throw new ServiceException(Messages.Study.DurationOrEndRequired);
            }

            var entity = new StudyLog
            {
                Subject = dto.Subject.Trim(),
                Topic = dto.Topic?.Trim(),
                SessionStart = start,
                SessionEnd = end,
                DurationMinutes = duration,
                FocusScore = dto.FocusScore,
                Notes = dto.Notes,
                UserId = userId
            };

            await _repo.AddAsync(entity);
            await _repo.SaveChangesAsync();
            return Map(entity);
        }

        public async Task<List<StudySessionResponseDto>> GetSessionsAsync(int userId, DateTime? from, DateTime? to)
        {
            var q = _db.StudyLogs.AsNoTracking().Where(s => s.UserId == userId);
            if (from.HasValue) q = q.Where(s => s.SessionStart >= from.Value);
            if (to.HasValue) q = q.Where(s => s.SessionStart < to.Value);

            var list = await q.OrderByDescending(s => s.SessionStart).ToListAsync();
            return list.Select(Map).ToList();
        }

        public async Task<StudyAnalyticsDto> GetAnalyticsAsync(int userId)
        {
            var all = await _db.StudyLogs.AsNoTracking()
                .Where(s => s.UserId == userId)
                .ToListAsync();

            var sevenDaysAgo = DateTime.UtcNow.Date.AddDays(-6);

            var last7Days = Enumerable.Range(0, 7)
                .Select(offset =>
                {
                    var d = sevenDaysAgo.AddDays(offset);
                    var mins = all.Where(s => s.SessionStart.Date == d).Sum(s => s.DurationMinutes);
                    return new DailyTotalDto { Date = d, TotalMinutes = mins };
                }).ToList();

            return new StudyAnalyticsDto
            {
                TotalMinutes = all.Sum(s => s.DurationMinutes),
                TotalSessions = all.Count,
                AverageFocus = all.Count == 0 ? 0 : Math.Round(all.Average(s => s.FocusScore), 2),
                BySubject = all.GroupBy(s => s.Subject)
                    .Select(g => new StudySubjectTotalDto
                    {
                        Subject = g.Key,
                        TotalMinutes = g.Sum(x => x.DurationMinutes),
                        Sessions = g.Count(),
                        AverageFocus = Math.Round(g.Average(x => (double)x.FocusScore), 2)
                    })
                    .OrderByDescending(x => x.TotalMinutes)
                    .ToList(),
                Last7Days = last7Days
            };
        }

        public async Task<StudyRecommendationDto> GetRecommendationAsync(int userId)
        {
            var analytics = await GetAnalyticsAsync(userId);

            if (analytics.TotalSessions == 0)
            {
                return new StudyRecommendationDto { Message = Messages.Study.NoSessionsYet };
            }

            var ranked = analytics.BySubject.OrderBy(s => s.TotalMinutes).ToList();
            var weak = ranked.Take(2).Select(s => s.Subject).ToList();
            var strong = analytics.BySubject.Take(2).Select(s => s.Subject).ToList();

            var todayMinutes = analytics.Last7Days.LastOrDefault()?.TotalMinutes ?? 0;

            string message;
            if (todayMinutes < 30)
                message = Messages.Study.LightStudyDay;
            else if (analytics.AverageFocus < 6)
                message = string.Format(Messages.Study.LowFocusTemplate, analytics.AverageFocus);
            else if (weak.Count > 0)
                message = string.Format(Messages.Study.SpendMoreOnTemplate, string.Join(", ", weak));
            else
                message = Messages.Study.GoodCadence;

            return new StudyRecommendationDto
            {
                Message = message,
                WeakSubjects = weak,
                StrongSubjects = strong
            };
        }

        private static StudySessionResponseDto Map(StudyLog s) => new()
        {
            Id = s.Id,
            Subject = s.Subject,
            Topic = s.Topic,
            SessionStart = s.SessionStart,
            SessionEnd = s.SessionEnd,
            DurationMinutes = s.DurationMinutes,
            FocusScore = s.FocusScore,
            Notes = s.Notes
        };
    }
}
