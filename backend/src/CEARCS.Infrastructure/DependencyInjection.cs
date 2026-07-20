using CEARCS.Application.Features.AI.Interfaces;
using CEARCS.Application.Features.Notifications.Interfaces;
using CEARCS.Application.Interfaces;
using CEARCS.Application.Settings;
using CEARCS.Infrastructure.AI.Clients;
using CEARCS.Infrastructure.AI.Prompts;
using CEARCS.Infrastructure.AI.Services;
using CEARCS.Infrastructure.BackgroundServices;
using CEARCS.Infrastructure.Notifications;
using CEARCS.Infrastructure.Persistence;
using CEARCS.Infrastructure.Realtime;
using CEARCS.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CEARCS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // PostgreSQL
        services.AddDbContext<CEARCSDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                npgsql => npgsql.MigrationsAssembly(typeof(CEARCSDbContext).Assembly.FullName)));

        // Generic repository
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

        // SignalR hub notifier
        services.AddScoped<IAlertHubNotifier, AlertHubNotifier>();

        // Initialize Firebase once at startup
        FirebaseNotificationService.InitializeOnce(configuration);

        // Notification service — real Firebase + Telegram implementation
        services.AddScoped<INotificationService, FirebaseNotificationService>();

        // Auto escalation worker
        services.AddHostedService<AlertEscalationWorker>();
        services.AddHostedService<TelegramBotListenerService>();

        // AI Foundation (Ollama / Gemma 4/)
        services.AddHttpClient<OllamaClient>((sp, client) =>
        {
            var settings = sp.GetRequiredService<IOptions<OllamaSettings>>().Value;
            client.BaseAddress = new Uri(settings.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(settings.RequestTimeoutSeconds);
        });
        services.AddSingleton<EmergencyPromptBuilder>();
        services.AddScoped<IAIService, OllamaAIService>();

        return services;
    }
}
