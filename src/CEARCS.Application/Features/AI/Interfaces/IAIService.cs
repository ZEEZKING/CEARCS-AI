using System.Threading;
using System.Threading.Tasks;
using CEARCS.Application.Features.AI.DTOs;

namespace CEARCS.Application.Features.AI.Interfaces;

public interface IAIService
{
    Task<EmergencyAnalysisResult> AnalyzeEmergencyAsync(
        EmergencyAnalysisRequest request,
        CancellationToken cancellationToken = default);
}
