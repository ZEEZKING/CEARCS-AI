using CEARCS.Application.Features.Admin.DTOs;
using CEARCS.Application.Features.Admin.Interfaces;
using CEARCS.Application.Features.Alerts.DTOs;
using CEARCS.Application.Interfaces;
using CEARCS.Domain.Enums;
using EmergencyAlertEntity = CEARCS.Domain.Entities.EmergencyAlert;
using StudentEntity = CEARCS.Domain.Entities.Student;
using AlertReporterEntity = CEARCS.Domain.Entities.AlertReporter;

namespace CEARCS.Application.Features.Admin.Implementation;

public class AdminDashboardService : IAdminDashboardService
{
    private readonly IRepository<EmergencyAlertEntity> _alertRepository;
    private readonly IRepository<StudentEntity> _studentRepository;
    private readonly IRepository<AlertReporterEntity> _reporterRepository;

    public AdminDashboardService(
        IRepository<EmergencyAlertEntity> alertRepository,
        IRepository<StudentEntity> studentRepository,
        IRepository<AlertReporterEntity> reporterRepository)
    {
        _alertRepository = alertRepository;
        _studentRepository = studentRepository;
        _reporterRepository = reporterRepository;
    }

    public async Task<DashboardResponse> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var allAlerts = (await _alertRepository.GetAllAsync(cancellationToken))
            .Where(a => a.AlertStatus != AlertStatus.Draft)
            .ToList();

        var today = DateTime.UtcNow.Date;


        int total = allAlerts.Count;
        int pending = allAlerts.Count(a => a.AlertStatus == AlertStatus.Pending);
        int acknowledged = allAlerts.Count(a => a.AlertStatus == AlertStatus.Acknowledged);
        int broadcasted = allAlerts.Count(a => a.AlertStatus == AlertStatus.Broadcasted);
        int autoEscalated = allAlerts.Count(a => a.AlertStatus == AlertStatus.AutoEscalated);
        int resolved = allAlerts.Count(a => a.AlertStatus == AlertStatus.Resolved);
        int closed = allAlerts.Count(a => a.AlertStatus == AlertStatus.Closed);

        int fireToday = allAlerts.Count(a => a.AlertType == AlertType.Fire && a.CreatedAt.Date == today);
        int medicalToday = allAlerts.Count(a => a.AlertType == AlertType.Medical && a.CreatedAt.Date == today);
        int securityToday = allAlerts.Count(a => a.AlertType == AlertType.Security && a.CreatedAt.Date == today);

        // Active = not Resolved or Closed
        int active = allAlerts.Count(a =>
            a.AlertStatus != AlertStatus.Resolved &&
            a.AlertStatus != AlertStatus.Closed);

        // Recent 20 alerts, newest first
        var recentAlerts = allAlerts
            .OrderByDescending(a => a.CreatedAt)
            .Take(20)
            .ToList();

        var recentDtos = new List<AlertResponse>();
        foreach (var alert in recentAlerts)
        {
            var student = await _studentRepository.GetAsync(alert.StudentId, cancellationToken);
            var reporters = await _reporterRepository.GetAllBySpecAsync(
                r => r.EmergencyAlertId == alert.Id, cancellationToken);

            recentDtos.Add(new AlertResponse(
                alert.Id,
                alert.StudentId,
                student?.FullName ?? "Unknown",
                alert.AlertType,
                alert.Latitude,
                alert.Longitude,
                alert.AlertStatus,
                alert.ConfidenceScore,
                reporters.Count,
                alert.AdminResponseDeadline,
                alert.LastReportedAt,
                alert.CreatedAt));
        }

        return new DashboardResponse(
            total, pending, acknowledged, broadcasted, autoEscalated,
            resolved, closed, fireToday, medicalToday, securityToday,
            active, recentDtos);
    }
}
