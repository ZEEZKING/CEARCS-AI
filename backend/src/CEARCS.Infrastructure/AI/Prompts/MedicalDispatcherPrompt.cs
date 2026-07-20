using CEARCS.Application.Features.AI.DTOs;

namespace CEARCS.Infrastructure.AI.Prompts;

public static class MedicalDispatcherPrompt
{
    public static string Build(EmergencyAnalysisRequest request)
    {
        return $$"""
        Output ONLY valid JSON matching exact schema:
        {
          "classification": "Medical",
          "severity": "Critical|High|Medium|Low",
          "priority": "P1|P2|P3|P4",
          "confidence": 0.95,
          "responseUrgency": "Immediate|High|Standard",
          "requiresImmediateEvacuation": false,
          "incidentSummary": "Max 15 words.",
          "dispatcherBrief": "Max 20 words.",
          "hazards": ["Max 3 items"],
          "recommendedUnits": ["Paramedics", "Campus Security"],
          "firstAidSteps": ["Max 3 items"]
        }

        Report: Medical emergency at ({{request.Latitude}},{{request.Longitude}}). {{request.Description}}
        """;
    }
}
