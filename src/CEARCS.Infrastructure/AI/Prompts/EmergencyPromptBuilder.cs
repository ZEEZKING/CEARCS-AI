using System;
using CEARCS.Application.Features.AI.DTOs;

namespace CEARCS.Infrastructure.AI.Prompts;

public class EmergencyPromptBuilder
{
    public string BuildSystemPrompt()
    {
        return BaseDispatcherPrompt.BuildSystemPrompt();
    }

    public string BuildUserPrompt(EmergencyAnalysisRequest request)
    {
        string prompt;
        switch (request.AlertType?.Trim())
        {
            case "Fire":
                prompt = FireDispatcherPrompt.Build(request);
                break;

            case "Medical":
                prompt = MedicalDispatcherPrompt.Build(request);
                break;

            case "Security":
                prompt = SecurityDispatcherPrompt.Build(request);
                break;

            default:
                prompt = BaseDispatcherPrompt.Build(request);
                break;
        }

        return prompt;
    }
}
