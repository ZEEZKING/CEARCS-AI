using System.Collections.Generic;

namespace CEARCS.Application.Features.Alerts.DTOs;

public record AlertAnalysisDto(
    string Classification,
    string Severity,
    double Confidence,
    string Priority,
    IReadOnlyList<string> Hazards,
    IReadOnlyList<string> FirstAidSteps,
    string IncidentSummary,
    string DispatcherBrief,
    IReadOnlyList<string> RecommendedUnits,
    bool RequiresImmediateEvacuation,
    string SuggestedCategory,
    bool IsAvailable = true,
    IReadOnlyList<string>? LikelyCauses = null,
    IReadOnlyList<string>? EscalationRisks = null,
    IReadOnlyList<string>? ResponderPrecautions = null,
    string? ResponseUrgency = null
);
