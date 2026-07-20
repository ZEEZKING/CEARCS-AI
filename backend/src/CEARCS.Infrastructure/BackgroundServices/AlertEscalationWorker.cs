using CEARCS.Application.Features.Alerts.Interfaces;
using CEARCS.Application.Features.Notifications.Interfaces;
using CEARCS.Application.Interfaces;
using CEARCS.Domain.Entities;
using CEARCS.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CEARCS.Infrastructure.BackgroundServices;


public class AlertEscalationWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<AlertEscalationWorker> logger) : BackgroundService
{
    private const int PollIntervalMs = 5_000;

    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly ILogger<AlertEscalationWorker> _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("AlertEscalationWorker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessOverdueAlertsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in AlertEscalationWorker.");
            }

            await Task.Delay(PollIntervalMs, stoppingToken);
        }

        _logger.LogInformation("AlertEscalationWorker stopped.");
    }

    private async Task ProcessOverdueAlertsAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();

        var alertRepository = scope.ServiceProvider.GetRequiredService<IRepository<EmergencyAlert>>();
        var alertService = scope.ServiceProvider.GetRequiredService<IAlertService>();
        var hubNotifier = scope.ServiceProvider.GetRequiredService<IAlertHubNotifier>();
        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

        var now = DateTime.UtcNow;

        var overdueAlerts = await alertRepository.GetAllBySpecAsync(
            a => a.AlertStatus == AlertStatus.Pending && a.AdminResponseDeadline <= now,
            cancellationToken);

        foreach (var alert in overdueAlerts)
        {
            _logger.LogWarning(
                "Auto-escalating alert {AlertId} (Type: {AlertType}) — no admin response within deadline.",
                alert.Id, alert.AlertType);

            await alertService.UpdateAlertStatusAsync(alert.Id, AlertStatus.AutoEscalated, cancellationToken);

            await ExecuteEscalationProtocolAsync(alert, hubNotifier, notificationService, cancellationToken);
        }
    }

    private async Task ExecuteEscalationProtocolAsync(
        EmergencyAlert alert,
        IAlertHubNotifier hubNotifier,
        INotificationService notificationService,
        CancellationToken cancellationToken)
    {
        var payload = new
        {
            AlertId = alert.Id,
            AlertType = alert.AlertType.ToString(),
            Latitude = alert.Latitude,
            Longitude = alert.Longitude,
            EscalatedAt = DateTime.UtcNow,
            AutoEscalated = true
        };

        switch (alert.AlertType)
        {
            case AlertType.Fire:
                await hubNotifier.BroadcastToGroupAsync("FacultyKiosks", "FireEmergency", payload, cancellationToken);
                await hubNotifier.BroadcastToGroupAsync("FireKiosk", "FireEmergency", payload, cancellationToken);
                await hubNotifier.BroadcastToGroupAsync("Students", "FireEmergency", payload, cancellationToken);
                await notificationService.BroadcastEmergencyNotificationAsync(alert, AlertType.Fire, cancellationToken);
                break;

            case AlertType.Security:
                await hubNotifier.BroadcastToGroupAsync("FacultyKiosks", "SecurityEmergency", payload, cancellationToken);
                await hubNotifier.BroadcastToGroupAsync("Students", "SecurityEmergency", payload, cancellationToken);
                await notificationService.BroadcastEmergencyNotificationAsync(alert, AlertType.Security, cancellationToken);
                break;

            case AlertType.Medical:
                // Medical: ClinicKiosk ONLY — no campus-wide broadcast
                await hubNotifier.BroadcastToGroupAsync("ClinicKiosk", "MedicalEmergency", payload, cancellationToken);
                break;
        }
    }
}
