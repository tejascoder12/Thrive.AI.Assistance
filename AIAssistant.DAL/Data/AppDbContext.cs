using AIAssistant.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace AIAssistant.DAL.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
        public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
        public DbSet<StudyLog> StudyLogs => Set<StudyLog>();
        public DbSet<SleepLog> SleepLogs => Set<SleepLog>();
        public DbSet<RunLog> RunLogs => Set<RunLog>();
        public DbSet<FoodLog> FoodLogs => Set<FoodLog>();
        public DbSet<Reminder> Reminders => Set<Reminder>();
        public DbSet<AIRecommendation> AIRecommendations => Set<AIRecommendation>();
        public DbSet<DailySummary> DailySummaries => Set<DailySummary>();
        public DbSet<Notification> Notifications => Set<Notification>();
        public DbSet<DeviceToken> DeviceTokens => Set<DeviceToken>();
        public DbSet<AssistantMessage> AssistantMessages => Set<AssistantMessage>();
        public DbSet<NudgeLedger> NudgeLedgers => Set<NudgeLedger>();
        public DbSet<WeeklyReport> WeeklyReports => Set<WeeklyReport>();
        public DbSet<UserGoal> UserGoals => Set<UserGoal>();
        public DbSet<DailyRoutine> DailyRoutines => Set<DailyRoutine>();
        public DbSet<FoodItem> FoodItems => Set<FoodItem>();
        public DbSet<WeightLog> WeightLogs => Set<WeightLog>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>(e =>
            {
                e.HasIndex(u => u.Email).IsUnique();
            });

            modelBuilder.Entity<RefreshToken>(e =>
            {
                e.HasIndex(rt => rt.Token).IsUnique();
                e.HasOne(rt => rt.User)
                    .WithMany(u => u.RefreshTokens)
                    .HasForeignKey(rt => rt.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ActivityLog>()
                .HasOne(x => x.User).WithMany(u => u.ActivityLogs)
                .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<StudyLog>()
                .HasOne(x => x.User).WithMany(u => u.StudyLogs)
                .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<SleepLog>()
                .HasOne(x => x.User).WithMany(u => u.SleepLogs)
                .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RunLog>()
                .HasOne(x => x.User).WithMany(u => u.RunLogs)
                .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<FoodLog>()
                .HasOne(x => x.User).WithMany(u => u.FoodLogs)
                .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Reminder>()
                .HasOne(x => x.User).WithMany(u => u.Reminders)
                .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<AIRecommendation>()
                .HasOne(x => x.User).WithMany(u => u.AIRecommendations)
                .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<DailySummary>(e =>
            {
                e.HasOne(x => x.User).WithMany(u => u.DailySummaries)
                    .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(x => new { x.UserId, x.Date }).IsUnique();
            });

            modelBuilder.Entity<Notification>(e =>
            {
                e.HasOne(x => x.User).WithMany(u => u.Notifications)
                    .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(x => new { x.UserId, x.IsRead });
            });

            modelBuilder.Entity<DeviceToken>(e =>
            {
                e.HasOne(x => x.User).WithMany(u => u.DeviceTokens)
                    .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(x => x.Token).IsUnique();
            });

            modelBuilder.Entity<AssistantMessage>(e =>
            {
                e.HasOne(x => x.User).WithMany(u => u.AssistantMessages)
                    .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(x => new { x.UserId, x.CreatedAt });
            });

            modelBuilder.Entity<NudgeLedger>(e =>
            {
                e.HasOne(x => x.User).WithMany()
                    .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(x => new { x.UserId, x.Kind }).IsUnique();
            });

            modelBuilder.Entity<WeeklyReport>(e =>
            {
                e.HasOne(x => x.User).WithMany()
                    .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(x => new { x.UserId, x.WeekStartDate }).IsUnique();
            });

            modelBuilder.Entity<UserGoal>(e =>
            {
                e.HasOne(x => x.User).WithMany()
                    .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(x => new { x.UserId, x.IsActive });
            });

            modelBuilder.Entity<DailyRoutine>(e =>
            {
                e.HasOne(x => x.User).WithMany()
                    .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(x => new { x.UserId, x.IsActive });
            });

            modelBuilder.Entity<FoodItem>(e =>
            {
                e.HasIndex(x => x.Name).IsUnique();
                e.HasIndex(x => x.Category);
            });

            modelBuilder.Entity<WeightLog>(e =>
            {
                e.HasOne(x => x.User).WithMany()
                    .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(x => new { x.UserId, x.LoggedAt });
            });
        }
    }
}
