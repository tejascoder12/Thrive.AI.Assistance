using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Helpers;
using AIAssistant.DAL.Data;
using AIAssistant.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace AIAssistant.BAL.Services
{
    public class ReminderService : IReminderService
    {
        private readonly AppDbContext _db;
        public ReminderService(AppDbContext db) { _db = db; }

        public async Task<ReminderResponseDto> CreateAsync(int userId, ReminderCreateDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Title))
                throw new ServiceException(Messages.Reminder.TitleRequired);

            var remindAt = DateTime.SpecifyKind(dto.RemindAt, DateTimeKind.Utc);
            if (remindAt <= DateTime.UtcNow)
                throw new ServiceException(Messages.Reminder.FutureDateRequired);

            var entity = new Reminder
            {
                Title = dto.Title.Trim(),
                Description = dto.Description,
                RemindAt = remindAt,
                Category = string.IsNullOrWhiteSpace(dto.Category) ? "general" : dto.Category,
                UserId = userId
            };
            _db.Reminders.Add(entity);
            await _db.SaveChangesAsync();
            return Map(entity);
        }

        public async Task<ReminderResponseDto> UpdateAsync(int userId, int id, ReminderUpdateDto dto)
        {
            var entity = await _db.Reminders.FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId)
                ?? throw new ServiceException(Messages.Reminder.NotFound, 404);

            if (!string.IsNullOrWhiteSpace(dto.Title)) entity.Title = dto.Title.Trim();
            if (dto.Description != null) entity.Description = dto.Description;
            if (dto.RemindAt.HasValue) entity.RemindAt = DateTime.SpecifyKind(dto.RemindAt.Value, DateTimeKind.Utc);
            if (!string.IsNullOrWhiteSpace(dto.Category)) entity.Category = dto.Category;
            if (dto.IsCompleted.HasValue) entity.IsCompleted = dto.IsCompleted.Value;

            await _db.SaveChangesAsync();
            return Map(entity);
        }

        public async Task DeleteAsync(int userId, int id)
        {
            var entity = await _db.Reminders.FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId)
                ?? throw new ServiceException(Messages.Reminder.NotFound, 404);

            _db.Reminders.Remove(entity);
            await _db.SaveChangesAsync();
        }

        public async Task<List<ReminderResponseDto>> GetPendingAsync(int userId)
        {
            var list = await _db.Reminders.AsNoTracking()
                .Where(r => r.UserId == userId && !r.IsCompleted)
                .OrderBy(r => r.RemindAt)
                .ToListAsync();
            return list.Select(Map).ToList();
        }

        public async Task<List<ReminderResponseDto>> GetAllAsync(int userId)
        {
            var list = await _db.Reminders.AsNoTracking()
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.RemindAt)
                .ToListAsync();
            return list.Select(Map).ToList();
        }

        public async Task<List<ReminderResponseDto>> TriggerDueAsync(int userId)
        {
            var now = DateTime.UtcNow;
            var due = await _db.Reminders
                .Where(r => r.UserId == userId
                            && !r.IsCompleted
                            && !r.IsTriggered
                            && r.RemindAt <= now)
                .ToListAsync();

            foreach (var r in due)
            {
                r.IsTriggered = true;
                r.TriggeredAt = now;
            }
            await _db.SaveChangesAsync();
            return due.Select(Map).ToList();
        }

        public async Task<ReminderResponseDto> TriggerByIdAsync(int userId, int id)
        {
            var entity = await _db.Reminders.FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId)
                ?? throw new ServiceException(Messages.Reminder.NotFound, 404);

            entity.IsTriggered = true;
            entity.TriggeredAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return Map(entity);
        }

        private static ReminderResponseDto Map(Reminder r) => new()
        {
            Id = r.Id,
            Title = r.Title,
            Description = r.Description,
            RemindAt = r.RemindAt,
            Category = r.Category,
            IsCompleted = r.IsCompleted,
            IsTriggered = r.IsTriggered,
            TriggeredAt = r.TriggeredAt,
            CreatedAt = r.CreatedAt
        };
    }
}
