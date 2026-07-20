using CEARCS.Application.Features.Admin.DTOs;
using CEARCS.Application.Features.Admin.Interfaces;
using CEARCS.Application.Features.Alerts.Interfaces;
using CEARCS.Application.Features.Audit.Interfaces;
using CEARCS.Application.Features.Notifications.Interfaces;
using CEARCS.Application.Interfaces;
using CEARCS.Domain.Enums;
using AdminEntity = CEARCS.Domain.Entities.Admin;
using EmergencyAlertEntity = CEARCS.Domain.Entities.EmergencyAlert;
using BroadcastActionEntity = CEARCS.Domain.Entities.BroadcastAction;

namespace CEARCS.Application.Features.Admin.Implementation;

public class AdminBroadcastService(
    IRepository<EmergencyAlertEntity> alertRepository,
    IRepository<BroadcastActionEntity> broadcastRepository,
    IRepository<AdminEntity> adminRepository,
    IAlertHubNotifier hubNotifier,
    INotificationService notificationService,
    IAlertService alertService,
    IAuditService auditService) : IAdminBroadcastService
{
    private readonly IRepository<EmergencyAlertEntity> _alertRepository = alertRepository;
    private readonly IRepository<BroadcastActionEntity> _broadcastRepository = broadcastRepository;
    private readonly IRepository<AdminEntity> _adminRepository = adminRepository;
    private readonly IAlertHubNotifier _hubNotifier = hubNotifier;
    private readonly INotificationService _notificationService = notificationService;
    private readonly IAlertService _alertService = alertService;
    private readonly IAuditService _auditService = auditService;

    public async Task BroadcastAsync(Guid adminId, BroadcastAlertRequest request, CancellationToken cancellationToken = default)
    {
        var alert = await _alertRepository.GetAsync(request.AlertId, cancellationToken)
            ?? throw new KeyNotFoundException($"Alert {request.AlertId} not found.");

        var admin = await _adminRepository.GetAsync(adminId, cancellationToken)
            ?? throw new KeyNotFoundException("Admin not found.");

        var broadcastAction = new BroadcastActionEntity
        {
            EmergencyAlertId = alert.Id,
            AdminId = adminId,
            AlertType = request.AlertType,
            BroadcastedAt = DateTime.UtcNow
        };

        await _broadcastRepository.AddAsync(broadcastAction, cancellationToken);
        await _alertService.UpdateAlertStatusAsync(alert.Id, AlertStatus.Broadcasted, cancellationToken);
        await RouteBroadcastAsync(alert, request.AlertType, cancellationToken);

        await _auditService.LogAsync(AuditActions.AlertBroadcasted, "EmergencyAlert",
            entityId: alert.Id, userId: adminId, userType: "Admin",
            description: $"{request.AlertType} alert broadcast by admin {adminId}",
            cancellationToken: cancellationToken);
    }

    private async Task RouteBroadcastAsync(
        EmergencyAlertEntity alert,
        AlertType alertType,
        CancellationToken cancellationToken)
    {
        var payload = new
        {
            AlertId = alert.Id,
            AlertType = alertType.ToString(),
            Latitude = alert.Latitude,
            Longitude = alert.Longitude,
            BroadcastedAt = DateTime.UtcNow
        };

        switch (alertType)
        {
            case AlertType.Fire:
                await _hubNotifier.BroadcastToGroupAsync("FacultyKiosks", "FireEmergency", payload, cancellationToken);
                await _hubNotifier.BroadcastToGroupAsync("FireKiosk", "FireEmergency", payload, cancellationToken);
                await _hubNotifier.BroadcastToGroupAsync("Students", "FireEmergency", payload, cancellationToken);
                await _notificationService.BroadcastEmergencyNotificationAsync(alert, alertType, cancellationToken);
                break;

            case AlertType.Security:
                await _hubNotifier.BroadcastToGroupAsync("FacultyKiosks", "SecurityEmergency", payload, cancellationToken);
                await _hubNotifier.BroadcastToGroupAsync("Students", "SecurityEmergency", payload, cancellationToken);
                await _notificationService.BroadcastEmergencyNotificationAsync(alert, alertType, cancellationToken);
                break;

            case AlertType.Medical:
                // Medical: ClinicKiosk ONLY — no campus-wide broadcast
                await _hubNotifier.BroadcastToGroupAsync("ClinicKiosk", "MedicalEmergency", payload, cancellationToken);
                break;
        }
    }
}
