using CEARCS.Domain.Enums;

namespace CEARCS.Application.Features.Alerts.DTOs;

public record CreateAlertRequest(
    AlertType AlertType,
    double Latitude,
    double Longitude,
    string? Description = null,
    AlertAnalysisDto? Analysis = null,
    Guid? AlertId = null
);

