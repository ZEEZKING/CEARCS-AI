namespace CEARCS.Application.Features.AI.DTOs;

public record EmergencyAnalysisResponse(
    bool Success,
    EmergencyAnalysisResult? Result,
    string? ErrorMessage = null,
    Guid? AlertId = null
);

