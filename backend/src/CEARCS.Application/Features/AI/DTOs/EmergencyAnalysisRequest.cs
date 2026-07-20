namespace CEARCS.Application.Features.AI.DTOs;

public record EmergencyAnalysisRequest(
    string Description,
    string? AlertType = null,
    double? Latitude = null,
    double? Longitude = null
);
