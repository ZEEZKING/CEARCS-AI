using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CEARCS.Application.Features.AI.DTOs;
using CEARCS.Application.Features.AI.Interfaces;
using CEARCS.Application.Features.Alerts.DTOs;
using CEARCS.Application.Features.Alerts.Interfaces;
using CEARCS.Application.Features.Audit.Interfaces;
using CEARCS.Application.Features.Notifications.Interfaces;
using CEARCS.Application.Interfaces;
using CEARCS.Application.Services;
using CEARCS.Application.Settings;
using CEARCS.Domain.Entities;
using CEARCS.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CEARCS.Application.Features.Alerts.Implementation;

public class AlertService(
    IRepository<EmergencyAlert> alertRepository,
    IRepository<AlertReporter> reporterRepository,
    IRepository<Student> studentRepository,
    IRepository<AlertAnalysis> analysisRepository,
    AlertClusteringService clusteringService,
    ICampusBoundaryService boundaryService,
    IAlertHubNotifier hubNotifier,
    IAuditService auditService,
    INotificationService notificationService,
    IAIService aiService,
    IOptions<OllamaSettings> ollamaSettings,
    ILogger<AlertService> logger) : IAlertService
{
    private const int AdminResponseDeadlineSeconds = 60;

    private readonly IRepository<EmergencyAlert> _alertRepository = alertRepository;
    private readonly IRepository<AlertReporter> _reporterRepository = reporterRepository;
    private readonly IRepository<Student> _studentRepository = studentRepository;
    private readonly IRepository<AlertAnalysis> _analysisRepository = analysisRepository;
    private readonly AlertClusteringService _clusteringService = clusteringService;
    private readonly ICampusBoundaryService _boundaryService = boundaryService;
    private readonly IAlertHubNotifier _hubNotifier = hubNotifier;
    private readonly IAuditService _auditService = auditService;
    private readonly INotificationService _notificationService = notificationService;
    private readonly IAIService _aiService = aiService;
    private readonly OllamaSettings _ollamaSettings = ollamaSettings.Value;
    private readonly ILogger<AlertService> _logger = logger;

    public async Task<AlertResponse> CreateAlertAsync(
        Guid studentId,
        CreateAlertRequest request,
        CancellationToken cancellationToken = default)
    {
        var student = await _studentRepository.GetAsync(studentId, cancellationToken)
            ?? throw new InvalidOperationException("Student not found.");

        if (!student.IsActive)
            throw new InvalidOperationException("Student account is inactive.");

        // Geo-fence: reject alerts from outside campus boundary
        if (!_boundaryService.IsWithinCampus(request.Latitude, request.Longitude))
            throw new InvalidOperationException(
                "Alert location is outside the campus boundary. " +
                "Emergency alerts can only be created from within campus premises.");

        // Attempt to cluster with an existing alert
        var clustered = await _clusteringService.TryClusterAsync(
            studentId, request.AlertType, request.Latitude, request.Longitude, cancellationToken);

        if (clustered is not null)
        {
            var reporters = await _reporterRepository.GetAllBySpecAsync(
                r => r.EmergencyAlertId == clustered.Id, cancellationToken);
            var existingAnalysis = await _analysisRepository.GetBySpecAsync(
                a => a.EmergencyAlertId == clustered.Id, cancellationToken);

            var clusterResponse = MapToResponse(clustered, student, reporters.Count, existingAnalysis);
            await _hubNotifier.NotifyAdminsNewAlertAsync(clusterResponse, cancellationToken);
            await _notificationService.BroadcastEmergencyNotificationAsync(clustered, request.AlertType, cancellationToken);

            await _auditService.LogAsync(AuditActions.AlertMerged, "EmergencyAlert",
                entityId: clustered.Id, userId: studentId, userType: "Student",
                description: $"Alert merged into cluster {clustered.Id}. ConfidenceScore={clustered.ConfidenceScore:F1}",
                cancellationToken: cancellationToken);

            return clusterResponse;
        }

        // No cluster found — create a new alert
        // Check if activating an existing Draft Alert or supplied Analysis
        EmergencyAlert? alert = null;
        AlertAnalysis? alertAnalysis = null;

        if (request.AlertId.HasValue && request.AlertId.Value != Guid.Empty)
        {
            var draftAlert = await _alertRepository.GetAsync(request.AlertId.Value, cancellationToken);
            if (draftAlert is not null && draftAlert.StudentId == studentId && draftAlert.AlertStatus == AlertStatus.Draft)
            {
                _logger.LogInformation("Draft reused. AlertId={AlertId}", draftAlert.Id);
                alert = draftAlert;
                alert.AlertStatus = AlertStatus.Pending;
                alert.AlertType = request.AlertType;
                alert.Latitude = request.Latitude;
                alert.Longitude = request.Longitude;
                alert.AdminResponseDeadline = DateTime.UtcNow.AddSeconds(AdminResponseDeadlineSeconds);
                alert.UpdatedAt = DateTime.UtcNow;
                alert.LastReportedAt = DateTime.UtcNow;

                alertAnalysis = await _analysisRepository.GetBySpecAsync(a => a.EmergencyAlertId == alert.Id, cancellationToken);
                if (alertAnalysis is not null)
                {
                    _logger.LogInformation("Draft activated. AlertId={AlertId}", alert.Id);
                    _logger.LogInformation("AI skipped. AlertId={AlertId}", alert.Id);
                    _logger.LogInformation("Alert activated. AlertId={AlertId}", alert.Id);
                    _logger.LogInformation("Duplicate inference prevented. AlertId={AlertId}", alert.Id);
                }
                else if (request.Analysis is not null && IsValidAnalysis(request.Analysis))
                {
                    alertAnalysis = new AlertAnalysis
                    {
                        Id = Guid.NewGuid(),
                        EmergencyAlertId = alert.Id,
                        Classification = request.Analysis.Classification,
                        Severity = request.Analysis.Severity,
                        Confidence = request.Analysis.Confidence,
                        Priority = request.Analysis.Priority,
                        Hazards = request.Analysis.Hazards.ToList(),
                        FirstAidSteps = request.Analysis.FirstAidSteps.ToList(),
                        IncidentSummary = request.Analysis.IncidentSummary,
                        DispatcherBrief = request.Analysis.DispatcherBrief,
                        RecommendedUnits = request.Analysis.RecommendedUnits.ToList(),
                        RequiresImmediateEvacuation = request.Analysis.RequiresImmediateEvacuation,
                        SuggestedCategory = request.Analysis.SuggestedCategory,
                        LikelyCauses = (request.Analysis.LikelyCauses ?? Array.Empty<string>()).ToList(),
                        EscalationRisks = (request.Analysis.EscalationRisks ?? Array.Empty<string>()).ToList(),
                        ResponderPrecautions = (request.Analysis.ResponderPrecautions ?? Array.Empty<string>()).ToList(),
                        ResponseUrgency = request.Analysis.ResponseUrgency ?? "Immediate",
                        IsAvailable = request.Analysis.IsAvailable
                    };
                    await _analysisRepository.AddAsync(alertAnalysis, cancellationToken);
                    alert.AlertAnalysis = alertAnalysis;
                    _logger.LogInformation("Draft activated. AlertId={AlertId}", alert.Id);
                    _logger.LogInformation("AI skipped. AlertId={AlertId}", alert.Id);
                    _logger.LogInformation("Alert activated. AlertId={AlertId}", alert.Id);
                    _logger.LogInformation("Duplicate inference prevented. AlertId={AlertId}", alert.Id);
                }

                await _alertRepository.UpdateAsync(alert, cancellationToken);
            }
        }

        if (alert is null)
        {
            var alertId = Guid.NewGuid();
            alert = new EmergencyAlert
            {
                Id = alertId,
                StudentId = studentId,
                AlertType = request.AlertType,
                Latitude = request.Latitude,
                Longitude = request.Longitude,
                AlertStatus = AlertStatus.Pending,
                ConfidenceScore = 1.0,
                AdminResponseDeadline = DateTime.UtcNow.AddSeconds(AdminResponseDeadlineSeconds),
                LastReportedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            if (request.Analysis is not null && IsValidAnalysis(request.Analysis))
            {
                _logger.LogInformation("Using existing AI analysis. AlertId={AlertId}", alertId);
                _logger.LogInformation("AI skipped. AlertId={AlertId}", alertId);
                _logger.LogInformation("Alert activated. AlertId={AlertId}", alertId);
                _logger.LogInformation("Duplicate inference prevented. AlertId={AlertId}", alertId);

                alertAnalysis = new AlertAnalysis
                {
                    Id = Guid.NewGuid(),
                    EmergencyAlertId = alertId,
                    Classification = request.Analysis.Classification,
                    Severity = request.Analysis.Severity,
                    Confidence = request.Analysis.Confidence,
                    Priority = request.Analysis.Priority,
                    Hazards = request.Analysis.Hazards.ToList(),
                    FirstAidSteps = request.Analysis.FirstAidSteps.ToList(),
                    IncidentSummary = request.Analysis.IncidentSummary,
                    DispatcherBrief = request.Analysis.DispatcherBrief,
                    RecommendedUnits = request.Analysis.RecommendedUnits.ToList(),
                    RequiresImmediateEvacuation = request.Analysis.RequiresImmediateEvacuation,
                    SuggestedCategory = request.Analysis.SuggestedCategory,
                    LikelyCauses = (request.Analysis.LikelyCauses ?? Array.Empty<string>()).ToList(),
                    EscalationRisks = (request.Analysis.EscalationRisks ?? Array.Empty<string>()).ToList(),
                    ResponderPrecautions = (request.Analysis.ResponderPrecautions ?? Array.Empty<string>()).ToList(),
                    ResponseUrgency = request.Analysis.ResponseUrgency ?? "Immediate",
                    IsAvailable = request.Analysis.IsAvailable
                };
            }
            else
            {
                _logger.LogInformation("Generating new AI analysis. AlertId={AlertId}", alertId);
                var stopwatch = Stopwatch.StartNew();
                try
                {
                    _logger.LogInformation("Invoking AI emergency analysis. AlertId={AlertId}, Model={Model}",
                        alertId, _ollamaSettings.Model);

                    var aiRequest = new Application.Features.AI.DTOs.EmergencyAnalysisRequest(
                        request.Description ?? $"Emergency report: {request.AlertType} reported at coordinates ({request.Latitude:F6}, {request.Longitude:F6})",
                        request.AlertType.ToString(),
                        request.Latitude,
                        request.Longitude);

                    var aiResult = await _aiService.AnalyzeEmergencyAsync(aiRequest, cancellationToken);
                    stopwatch.Stop();

                    if (aiResult is not null)
                    {
                        _logger.LogInformation("AI emergency analysis completed successfully. AlertId={AlertId}, Model={Model}, DurationMs={DurationMs}",
                            alertId, _ollamaSettings.Model, stopwatch.ElapsedMilliseconds);

                        alertAnalysis = new AlertAnalysis
                        {
                            Id = Guid.NewGuid(),
                            EmergencyAlertId = alertId,
                            Classification = aiResult.Classification,
                            Severity = aiResult.Severity,
                            Confidence = aiResult.Confidence,
                            Priority = aiResult.Priority,
                            Hazards = aiResult.Hazards.ToList(),
                            FirstAidSteps = aiResult.FirstAidSteps.ToList(),
                            IncidentSummary = aiResult.IncidentSummary,
                            DispatcherBrief = aiResult.DispatcherBrief,
                            RecommendedUnits = aiResult.RecommendedUnits.ToList(),
                            RequiresImmediateEvacuation = aiResult.RequiresImmediateEvacuation,
                            SuggestedCategory = aiResult.SuggestedCategory,
                            LikelyCauses = (aiResult.LikelyCauses ?? Array.Empty<string>()).ToList(),
                            EscalationRisks = (aiResult.EscalationRisks ?? Array.Empty<string>()).ToList(),
                            ResponderPrecautions = (aiResult.ResponderPrecautions ?? Array.Empty<string>()).ToList(),
                            ResponseUrgency = aiResult.ResponseUrgency ?? "Immediate",
                            IsAvailable = true
                        };
                    }
                    else
                    {
                        _logger.LogWarning("AI emergency analysis returned null. Alert creation will proceed without analysis.");
                        alertAnalysis = null;
                    }
                }
                catch (Exception ex)
                {
                    stopwatch.Stop();
                    _logger.LogWarning(ex, "AI emergency analysis failed. AlertId={AlertId}, Model={Model}, DurationMs={DurationMs}. Alert creation will proceed without analysis.",
                        alertId, _ollamaSettings.Model, stopwatch.ElapsedMilliseconds);
                    alertAnalysis = null;
                }
            }

            alert.AlertAnalysis = alertAnalysis;
            await _alertRepository.AddAsync(alert, cancellationToken);
        }

        // Add the originating student as the first reporter if not already added
        var existingReporter = await _reporterRepository.GetBySpecAsync(
            r => r.EmergencyAlertId == alert.Id && r.StudentId == studentId, cancellationToken);
        if (existingReporter is null)
        {
            var firstReporter = new AlertReporter
            {
                Id = Guid.NewGuid(),
                EmergencyAlertId = alert.Id,
                StudentId = studentId,
                ReportedAt = DateTime.UtcNow
            };
            await _reporterRepository.AddAsync(firstReporter, cancellationToken);
        }

        var reportersCount = (await _reporterRepository.GetAllBySpecAsync(r => r.EmergencyAlertId == alert.Id, cancellationToken)).Count;
        var response = MapToResponse(alert, student, Math.Max(1, reportersCount), alertAnalysis);
        await _hubNotifier.NotifyAdminsNewAlertAsync(response, cancellationToken);
        await _notificationService.BroadcastEmergencyNotificationAsync(alert, request.AlertType, cancellationToken);

        await _auditService.LogAsync(AuditActions.AlertCreated, "EmergencyAlert",
            entityId: alert.Id, userId: studentId, userType: "Student",
            description: $"New {request.AlertType} alert created at ({request.Latitude:F6},{request.Longitude:F6})",
            cancellationToken: cancellationToken);

        return response;
    }

    public async Task<Guid> CreateDraftAlertAsync(
        Guid studentId,
        Application.Features.AI.DTOs.EmergencyAnalysisRequest request,
        Application.Features.AI.DTOs.EmergencyAnalysisResult aiResult,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<AlertType>(request.AlertType, true, out var parsedType))
        {
            parsedType = AlertType.Security;
        }

        var draftId = Guid.NewGuid();
        var draftAlert = new EmergencyAlert
        {
            Id = draftId,
            StudentId = studentId,
            AlertType = parsedType,
            Latitude = request.Latitude ?? 0,
            Longitude = request.Longitude ?? 0,
            AlertStatus = AlertStatus.Draft,
            ConfidenceScore = aiResult.Confidence,
            AdminResponseDeadline = DateTime.UtcNow.AddDays(1),
            LastReportedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var alertAnalysis = new AlertAnalysis
        {
            Id = Guid.NewGuid(),
            EmergencyAlertId = draftId,
            Classification = aiResult.Classification,
            Severity = aiResult.Severity,
            Confidence = aiResult.Confidence,
            Priority = aiResult.Priority,
            Hazards = aiResult.Hazards.ToList(),
            FirstAidSteps = aiResult.FirstAidSteps.ToList(),
            IncidentSummary = aiResult.IncidentSummary,
            DispatcherBrief = aiResult.DispatcherBrief,
            RecommendedUnits = aiResult.RecommendedUnits.ToList(),
            RequiresImmediateEvacuation = aiResult.RequiresImmediateEvacuation,
            SuggestedCategory = aiResult.SuggestedCategory,
            LikelyCauses = (aiResult.LikelyCauses ?? Array.Empty<string>()).ToList(),
            EscalationRisks = (aiResult.EscalationRisks ?? Array.Empty<string>()).ToList(),
            ResponderPrecautions = (aiResult.ResponderPrecautions ?? Array.Empty<string>()).ToList(),
            ResponseUrgency = aiResult.ResponseUrgency ?? "Immediate",
            IsAvailable = true
        };

        draftAlert.AlertAnalysis = alertAnalysis;
        await _alertRepository.AddAsync(draftAlert, cancellationToken);

        _logger.LogInformation("Draft created. AlertId={AlertId}, StudentId={StudentId}", draftId, studentId);
        return draftId;
    }

    public async Task<IReadOnlyList<AlertResponse>> GetAllAlertsAsync(CancellationToken cancellationToken = default)
    {
        var allAlerts = await _alertRepository.GetAllAsync(cancellationToken);
        var alerts = allAlerts.Where(a => a.AlertStatus != AlertStatus.Draft).ToList();
        var result = new List<AlertResponse>();

        foreach (var alert in alerts)
        {
            var student = await _studentRepository.GetAsync(alert.StudentId, cancellationToken);
            var reporters = await _reporterRepository.GetAllBySpecAsync(
                r => r.EmergencyAlertId == alert.Id, cancellationToken);
            var analysis = await _analysisRepository.GetBySpecAsync(
                a => a.EmergencyAlertId == alert.Id, cancellationToken);

            result.Add(MapToResponse(alert, student, reporters.Count, analysis));
        }

        return [.. result.OrderByDescending(a => a.CreatedAt)];
    }

    public async Task<AlertDetailsResponse> GetAlertByIdAsync(Guid alertId, CancellationToken cancellationToken = default)
    {
        var alert = await _alertRepository.GetAsync(alertId, cancellationToken)
            ?? throw new KeyNotFoundException($"Alert {alertId} not found.");

        var student = await _studentRepository.GetAsync(alert.StudentId, cancellationToken);
        var reporters = await _reporterRepository.GetAllBySpecAsync(
            r => r.EmergencyAlertId == alertId, cancellationToken);
        var analysis = await _analysisRepository.GetBySpecAsync(
            a => a.EmergencyAlertId == alertId, cancellationToken);

        var reporterDtos = new List<AlertReporterDto>();
        foreach (var r in reporters)
        {
            var reporterStudent = await _studentRepository.GetAsync(r.StudentId, cancellationToken);
            reporterDtos.Add(new AlertReporterDto(
                r.StudentId,
                reporterStudent?.FullName ?? "Unknown",
                r.ReportedAt));
        }

        var analysisDto = MapToAnalysisDto(analysis);

        return new AlertDetailsResponse(
            alert.Id,
            alert.StudentId,
            student?.FullName ?? "Unknown",
            alert.AlertType,
            alert.Latitude,
            alert.Longitude,
            alert.AlertStatus,
            alert.ConfidenceScore,
            alert.AdminResponseDeadline,
            alert.LastReportedAt,
            alert.CreatedAt,
            reporterDtos,
            analysisDto);
    }

    public async Task AcknowledgeAlertAsync(Guid alertId, Guid adminId, CancellationToken cancellationToken = default)
    {
        var alert = await _alertRepository.GetAsync(alertId, cancellationToken)
            ?? throw new KeyNotFoundException($"Alert {alertId} not found.");

        if (alert.AlertStatus != AlertStatus.Pending)
            throw new InvalidOperationException("Only pending alerts can be acknowledged.");

        alert.AlertStatus = AlertStatus.Acknowledged;
        alert.UpdatedAt = DateTime.UtcNow;

        await _alertRepository.UpdateAsync(alert, cancellationToken);

        await _hubNotifier.BroadcastToGroupAsync(
            "Admins",
            "AlertAcknowledged",
            new { AlertId = alertId, AdminId = adminId, AcknowledgedAt = DateTime.UtcNow },
            cancellationToken);

        await _auditService.LogAsync(AuditActions.AlertAcknowledged, "EmergencyAlert",
            entityId: alertId, userId: adminId, userType: "Admin",
            description: $"Alert acknowledged by admin {adminId}",
            cancellationToken: cancellationToken);
    }

    public async Task UpdateAlertStatusAsync(Guid alertId, AlertStatus newStatus, CancellationToken cancellationToken = default)
    {
        var alert = await _alertRepository.GetAsync(alertId, cancellationToken)
            ?? throw new KeyNotFoundException($"Alert {alertId} not found.");

        alert.AlertStatus = newStatus;
        alert.UpdatedAt = DateTime.UtcNow;

        await _alertRepository.UpdateAsync(alert, cancellationToken);
    }

    public async Task ResolveAlertAsync(Guid alertId, Guid adminId, CancellationToken cancellationToken = default)
    {
        var alert = await _alertRepository.GetAsync(alertId, cancellationToken)
            ?? throw new KeyNotFoundException($"Alert {alertId} not found.");

        if (alert.AlertStatus == AlertStatus.Resolved)
            throw new InvalidOperationException("Alert is already resolved.");

        if (alert.AlertStatus == AlertStatus.Closed)
            throw new InvalidOperationException("Cannot resolve a closed alert.");

        alert.AlertStatus = AlertStatus.Resolved;
        alert.UpdatedAt = DateTime.UtcNow;

        var resolvedPayload = new { AlertId = alertId, AdminId = adminId, ResolvedAt = DateTime.UtcNow };
        await _hubNotifier.BroadcastToGroupAsync("Admins", "AlertResolved", resolvedPayload, cancellationToken);
        await _hubNotifier.BroadcastToGroupAsync("FacultyKiosks", "AlertResolved", resolvedPayload, cancellationToken);
        await _hubNotifier.BroadcastToGroupAsync("FireKiosk", "AlertResolved", resolvedPayload, cancellationToken);
        await _hubNotifier.BroadcastToGroupAsync("ClinicKiosk", "AlertResolved", resolvedPayload, cancellationToken);
        await _hubNotifier.BroadcastToGroupAsync("Students", "AlertResolved", resolvedPayload, cancellationToken);

        await _auditService.LogAsync(AuditActions.AlertResolved, "EmergencyAlert",
            entityId: alertId, userId: adminId, userType: "Admin",
            description: $"Alert resolved by admin {adminId}",
            cancellationToken: cancellationToken);
    }

    public async Task CloseAlertAsync(Guid alertId, Guid adminId, CancellationToken cancellationToken = default)
    {
        var alert = await _alertRepository.GetAsync(alertId, cancellationToken)
            ?? throw new KeyNotFoundException($"Alert {alertId} not found.");

        if (alert.AlertStatus != AlertStatus.Resolved)
            throw new InvalidOperationException("Only resolved alerts can be closed.");

        if (alert.AlertStatus == AlertStatus.Closed)
            throw new InvalidOperationException("Alert is already closed.");

        alert.AlertStatus = AlertStatus.Closed;
        alert.UpdatedAt = DateTime.UtcNow;

        await _alertRepository.UpdateAsync(alert, cancellationToken);

        var closedPayload = new { AlertId = alertId, AdminId = adminId, ClosedAt = DateTime.UtcNow };
        await _hubNotifier.BroadcastToGroupAsync("Admins", "AlertClosed", closedPayload, cancellationToken);
        await _hubNotifier.BroadcastToGroupAsync("FacultyKiosks", "AlertClosed", closedPayload, cancellationToken);
        await _hubNotifier.BroadcastToGroupAsync("FireKiosk", "AlertClosed", closedPayload, cancellationToken);
        await _hubNotifier.BroadcastToGroupAsync("ClinicKiosk", "AlertClosed", closedPayload, cancellationToken);
        await _hubNotifier.BroadcastToGroupAsync("Students", "AlertClosed", closedPayload, cancellationToken);

        await _auditService.LogAsync(AuditActions.AlertClosed, "EmergencyAlert",
            entityId: alertId, userId: adminId, userType: "Admin",
            description: $"Alert closed by admin {adminId}",
            cancellationToken: cancellationToken);
    }

    private static AlertResponse MapToResponse(EmergencyAlert alert, Student? student, int reporterCount, AlertAnalysis? analysis)
        => new(
            alert.Id,
            alert.StudentId,
            student?.FullName ?? "Unknown",
            alert.AlertType,
            alert.Latitude,
            alert.Longitude,
            alert.AlertStatus,
            alert.ConfidenceScore,
            reporterCount,
            alert.AdminResponseDeadline,
            alert.LastReportedAt,
            alert.CreatedAt,
            MapToAnalysisDto(analysis));

    private static AlertAnalysisDto? MapToAnalysisDto(AlertAnalysis? analysis)
        => analysis is null ? null : new AlertAnalysisDto(
            analysis.Classification,
            analysis.Severity,
            analysis.Confidence,
            analysis.Priority,
            analysis.Hazards,
            analysis.FirstAidSteps,
            analysis.IncidentSummary,
            analysis.DispatcherBrief,
            analysis.RecommendedUnits,
            analysis.RequiresImmediateEvacuation,
            analysis.SuggestedCategory,
            analysis.IsAvailable,
            analysis.LikelyCauses,
            analysis.EscalationRisks,
            analysis.ResponderPrecautions,
            analysis.ResponseUrgency);

    private static bool IsValidAnalysis(AlertAnalysisDto? analysis)
    {
        if (analysis is null)
            return false;

        if (string.IsNullOrWhiteSpace(analysis.Classification) ||
            string.IsNullOrWhiteSpace(analysis.Severity) ||
            string.IsNullOrWhiteSpace(analysis.Priority) ||
            string.IsNullOrWhiteSpace(analysis.IncidentSummary) ||
            string.IsNullOrWhiteSpace(analysis.DispatcherBrief))
        {
            return false;
        }

        if (double.IsNaN(analysis.Confidence) || double.IsInfinity(analysis.Confidence) ||
            analysis.Confidence < 0 || analysis.Confidence > 1.0)
        {
            return false;
        }

        if (analysis.Hazards is null || analysis.FirstAidSteps is null || analysis.RecommendedUnits is null)
        {
            return false;
        }

        return true;
    }
}
