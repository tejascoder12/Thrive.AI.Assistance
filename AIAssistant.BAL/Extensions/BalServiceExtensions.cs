using AIAssistant.BAL.BackgroundJobs;
using AIAssistant.BAL.Helpers;
using AIAssistant.BAL.Services;
using AIAssistant.BAL.Services.AI;
using AIAssistant.BAL.Services.Nudges;
using AIAssistant.BAL.Services.Push;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AIAssistant.BAL.Extensions
{
    public static class BalServiceExtensions
    {
        public static IServiceCollection AddBal(this IServiceCollection services, IConfiguration config)
        {
            services.Configure<JwtOptions>(config.GetSection(JwtOptions.SectionName));
            services.Configure<AiOptions>(config.GetSection(AiOptions.SectionName));
            services.Configure<FcmOptions>(config.GetSection(FcmOptions.SectionName));

            // Per-request client metadata (timezone offset header).
            services.AddScoped<ClientContext>();

            services.AddScoped<ITokenService, TokenService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IActivityService, ActivityService>();
            services.AddScoped<IStudyService, StudyService>();
            services.AddScoped<IHealthService, HealthService>();
            services.AddScoped<IFoodService, FoodService>();
            services.AddScoped<IFoodCatalogService, FoodCatalogService>();
            services.AddScoped<IGamificationService, GamificationService>();
            services.AddScoped<IAnalyticsService, AnalyticsService>();
            services.AddScoped<IReminderService, ReminderService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<IGoalService, GoalService>();
            services.AddScoped<IRoutineService, RoutineService>();
            services.AddScoped<IProfileService, ProfileService>();

            // AI layer
            services.AddHttpClient<OllamaProvider>();
            services.AddHttpClient<GroqProvider>();
            services.AddScoped<IAiRouter, AiRouter>();
            services.AddMemoryCache(opts => { opts.SizeLimit = 1024; });
            services.AddSingleton<IAiResponseCache, AiResponseCache>();
            services.AddSingleton<IIntentFastParser, IntentFastParser>();
            services.AddScoped<IAssistantService, AssistantService>();

            // Notification + push layer
            services.AddHttpClient<FcmService>();
            services.AddSingleton<IFcmService>(sp =>
                sp.GetRequiredService<FcmService>()); // FcmService is registered as transient via AddHttpClient; expose as singleton via wrapper
            services.AddScoped<INotificationService, NotificationService>();
            services.AddScoped<INotificationActionService, NotificationActionService>();
            services.AddHostedService<ReminderTriggerHostedService>();

            // Smart nudges: behavior analyzer + rules engine + 5-min poller.
            services.AddScoped<UserBehaviorAnalyzer>();
            services.AddScoped<INudgeCopywriter, AiNudgeCopywriter>();
            services.AddScoped<SmartNudgeService>();
            services.AddHostedService<SmartNudgeHostedService>();

            // Weekly AI report + daily summary population.
            services.AddScoped<IWeeklyReportService, WeeklyReportService>();
            services.AddHostedService<WeeklyReportHostedService>();

            return services;
        }
    }
}
