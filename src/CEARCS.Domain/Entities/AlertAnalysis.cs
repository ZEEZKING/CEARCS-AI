using System;
using System.Collections.Generic;
using CEARCS.Domain.Entities.Common;

namespace CEARCS.Domain.Entities;

public class AlertAnalysis : BaseEntity
{
    public Guid EmergencyAlertId { get; set; }
    public string Classification { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public string Priority { get; set; } = string.Empty;
    public List<string> Hazards { get; set; } = new();
    public List<string> FirstAidSteps { get; set; } = new();
    public string IncidentSummary { get; set; } = string.Empty;
    public string DispatcherBrief { get; set; } = string.Empty;
    public List<string> RecommendedUnits { get; set; } = new();
    public bool RequiresImmediateEvacuation { get; set; }
    public string SuggestedCategory { get; set; } = string.Empty;
    public List<string> LikelyCauses { get; set; } = new();
    public List<string> EscalationRisks { get; set; } = new();
    public List<string> ResponderPrecautions { get; set; } = new();
    public string ResponseUrgency { get; set; } = string.Empty;
    public bool IsAvailable { get; set; } = true;

    public EmergencyAlert EmergencyAlert { get; set; } = null!;
}
