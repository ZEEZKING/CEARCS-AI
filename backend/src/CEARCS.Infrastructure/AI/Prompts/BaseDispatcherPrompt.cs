using CEARCS.Application.Features.AI.DTOs;

namespace CEARCS.Infrastructure.AI.Prompts;

public static class BaseDispatcherPrompt
{
    public static string BuildSystemPrompt()
    {
        return "Return ONLY valid JSON matching exact schema. No markdown, no explanations, no reasoning, no code fences.";
    }

    public static string Build(EmergencyAnalysisRequest request)
    {
        var category = request.AlertType ?? "Other";
        return $$"""
        Output ONLY valid JSON matching exact schema:
        {
          "classification": "{{category}}",
          "severity": "Critical|High|Medium|Low",
          "priority": "P1|P2|P3|P4",
          "confidence": 0.95,
          "responseUrgency": "Immediate|High|Standard",
          "requiresImmediateEvacuation": false,
          "incidentSummary": "Max 15 words.",
          "dispatcherBrief": "Max 20 words.",
          "hazards": ["Max 3 items"],
          "recommendedUnits": ["Campus Security"],
          "firstAidSteps": ["Max 3 items"]
        }

        Report: {{category}} emergency at ({{request.Latitude}},{{request.Longitude}}). {{request.Description}}
        """;
    }
}
