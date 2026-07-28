using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Services.Nutrition;
using AIAssistant.DAL.Data;
using AIAssistant.DAL.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AIAssistant.BAL.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly AppDbContext _db;
        private readonly IUserRepository _users;
        private readonly IActivityService _activity;
        private readonly IStudyService _study;
        private readonly IHealthService _health;
        private readonly IFoodService _food;
        private readonly IReminderService _reminder;
        private readonly IGoalService _goals;

        public DashboardService(
            AppDbContext db,
            IUserRepository users,
            IActivityService activity,
            IStudyService study,
            IHealthService health,
            IFoodService food,
            IReminderService reminder,
            IGoalService goals)
        {
            _db = db;
            _users = users;
            _activity = activity;
            _study = study;
            _health = health;
            _food = food;
            _reminder = reminder;
            _goals = goals;
        }

        public async Task<DashboardDto> GetAsync(int userId)
        {
            var today = DateTime.UtcNow.Date;
            var weekStart = today.AddDays(-6);
            var tomorrow = today.AddDays(1);

            var user = await _users.GetByIdAsync(userId);

            var todayStudy = await _db.StudyLogs
                .Where(s => s.UserId == userId && s.SessionStart >= today && s.SessionStart < tomorrow)
                .SumAsync(s => (int?)s.DurationMinutes) ?? 0;

            var weekStudy = await _db.StudyLogs
                .Where(s => s.UserId == userId && s.SessionStart >= weekStart)
                .ToListAsync();

            var topSubject = weekStudy
                .GroupBy(s => s.Subject)
                .OrderByDescending(g => g.Sum(x => x.DurationMinutes))
                .FirstOrDefault()?.Key;

            var sleepLast = await _db.SleepLogs
                .Where(s => s.UserId == userId)
                .OrderByDescending(s => s.WakeTime)
                .FirstOrDefaultAsync();

            var sleeps7 = await _db.SleepLogs
                .Where(s => s.UserId == userId && s.SleepTime >= weekStart)
                .ToListAsync();

            var todayRuns = await _db.RunLogs
                .Where(r => r.UserId == userId && r.RunDate >= today && r.RunDate < tomorrow)
                .ToListAsync();

            var weekRuns = await _db.RunLogs
                .Where(r => r.UserId == userId && r.RunDate >= weekStart)
                .ToListAsync();

            var todayFood = await _db.FoodLogs
                .Where(f => f.UserId == userId && f.LoggedAt >= today && f.LoggedAt < tomorrow)
                .ToListAsync();

            // Activity-based burn: MET formula applied per activity type, scaled by
            // the user's real body metrics. Runs are counted separately via
            // RunLog.Calories (already estimated on insert).
            var todayActivities = await _db.ActivityLogs
                .Where(a => a.UserId == userId && a.StartTime >= today && a.StartTime < tomorrow)
                .ToListAsync();
            var activityBurn = todayActivities.Sum(a =>
                CalorieBurnCalculator.CaloriesForActivity(a.Type, a.DurationMinutes,
                    user?.WeightKg, user?.Age, user?.Gender));
            var todayBurned = todayRuns.Sum(r => r.Calories) + activityBurn;
            var todayConsumed = todayFood.Sum(f => f.Calories);

            var productivity = await _activity.GetProductivityScoreAsync(userId, today);

            var aiRecs = new List<string>();
            aiRecs.Add((await _study.GetRecommendationAsync(userId)).Message);
            aiRecs.Add((await _health.GetRecommendationAsync(userId)).Message);
            aiRecs.Add((await _food.GetRecommendationAsync(userId)).Message);
            aiRecs.Add(productivity.Verdict);

            var upcoming = (await _reminder.GetPendingAsync(userId))
                .Take(5).ToList();

            // Latest stored AI insights (weekly-report suggestions land here).
            var insights = await _db.AIRecommendations.AsNoTracking()
                .Where(r => r.UserId == userId && !r.IsRead)
                .OrderByDescending(r => r.GeneratedAt)
                .Take(5)
                .Select(r => new InsightDto
                {
                    Id = r.Id,
                    Category = r.Category,
                    Text = r.Suggestion,
                    Priority = r.Priority,
                    GeneratedAt = r.GeneratedAt,
                })
                .ToListAsync();

            List<GoalProgressDto> goalProgress;
            try { goalProgress = await _goals.GetProgressAsync(userId); }
            catch { goalProgress = new List<GoalProgressDto>(); }

            return new DashboardDto
            {
                Date = today,
                User = new UserDto
                {
                    Id = user?.Id ?? userId,
                    Email = user?.Email ?? string.Empty,
                    FullName = user?.FullName ?? string.Empty
                },
                Study = new StudyStatsBlock
                {
                    TodayMinutes = todayStudy,
                    WeekMinutes = weekStudy.Sum(s => s.DurationMinutes),
                    AverageFocus = weekStudy.Count == 0 ? 0 : Math.Round(weekStudy.Average(s => (double)s.FocusScore), 2),
                    TopSubject = topSubject
                },
                Sleep = new SleepStatsBlock
                {
                    LastNightMinutes = sleepLast?.DurationMinutes ?? 0,
                    Last7DayAverageMinutes = sleeps7.Count == 0 ? 0 : (int)sleeps7.Average(s => s.DurationMinutes),
                    AverageQuality = sleeps7.Count == 0 ? 0 : Math.Round(sleeps7.Average(s => (double)s.QualityScore), 2)
                },
                Run = new RunStatsBlock
                {
                    TodayKm = Math.Round(todayRuns.Sum(r => r.DistanceKm), 2),
                    WeekKm = Math.Round(weekRuns.Sum(r => r.DistanceKm), 2),
                    TodayCalories = todayRuns.Sum(r => r.Calories),
                    WeekCalories = weekRuns.Sum(r => r.Calories)
                },
                Food = new FoodStatsBlock
                {
                    TodayCalories = todayConsumed,
                    TodayJunkCount = todayFood.Count(f => f.IsJunk),
                    TodayBurnedCalories = todayBurned,
                    TodayNetCalories = todayConsumed - todayBurned
                },
                ProductivityScore = productivity.Score,
                AIRecommendations = aiRecs,
                UpcomingReminders = upcoming,
                Insights = insights,
                GoalProgress = goalProgress
            };
        }
    }
}
