using CEARCS.Application.Features.Alerts.DTOs;

namespace CEARCS.Application.Features.Alerts.Interfaces;

public interface IAlertService
{
    Task<AlertResponse> CreateAlertAsync(Guid studentId, CreateAlertRequest request, CancellationToken cancellationToken = default);
    Task<Guid> CreateDraftAlertAsync(Guid studentId, AI.DTOs.EmergencyAnalysisRequest request, AI.DTOs.EmergencyAnalysisResult aiResult, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AlertResponse>> GetAllAlertsAsync(CancellationToken cancellationToken = default);

    Task<AlertDetailsResponse> GetAlertByIdAsync(Guid alertId, CancellationToken cancellationToken = default);
    Task AcknowledgeAlertAsync(Guid alertId, Guid adminId, CancellationToken cancellationToken = default);
    Task ResolveAlertAsync(Guid alertId, Guid adminId, CancellationToken cancellationToken = default);
    Task CloseAlertAsync(Guid alertId, Guid adminId, CancellationToken cancellationToken = default);
    Task UpdateAlertStatusAsync(Guid alertId, Domain.Enums.AlertStatus newStatus, CancellationToken cancellationToken = default);
}
