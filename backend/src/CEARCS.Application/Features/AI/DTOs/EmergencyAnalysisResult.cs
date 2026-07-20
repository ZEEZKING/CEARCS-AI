using System.Collections.Generic;

namespace CEARCS.Application.Features.AI.DTOs;

public record EmergencyAnalysisResult(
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
    IReadOnlyList<string>? LikelyCauses = null,
    IReadOnlyList<string>? EscalationRisks = null,
    IReadOnlyList<string>? ResponderPrecautions = null,
    string? ResponseUrgency = null
);
