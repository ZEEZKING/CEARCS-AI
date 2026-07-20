using System;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using CEARCS.Application.Features.AI.DTOs;
using CEARCS.Application.Features.AI.Interfaces;
using CEARCS.Application.Features.Alerts.Interfaces;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace CEARCS.Web.Controllers;

[ApiController]
[Route("api/ai")]
[Authorize]
public class AIController : ControllerBase
{
    private readonly IAIService _aiService;
    private readonly IAlertService _alertService;
    private readonly IValidator<EmergencyAnalysisRequest> _validator;
    private readonly ILogger<AIController> _logger;

    public AIController(
        IAIService aiService,
        IAlertService alertService,
        IValidator<EmergencyAnalysisRequest> validator,
        ILogger<AIController> logger)
    {
        _aiService = aiService;
        _alertService = alertService;
        _validator = validator;
        _logger = logger;
    }

    [HttpPost("analyze")]
    public async Task<IActionResult> AnalyzeEmergency(
        [FromBody] EmergencyAnalysisRequest request,
        CancellationToken cancellationToken = default)
    {
        var validationResult = await _validator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            var errors = string.Join("; ", validationResult.Errors.Select(e => e.ErrorMessage));
            _logger.LogWarning("AI analyze validation failed: {Errors}", errors);
            return BadRequest(new EmergencyAnalysisResponse(false, null, errors));
        }

        _logger.LogInformation("[Stage 1/5] Backend Controller entered. Processing POST /api/ai/analyze for AlertType={AlertType}", request.AlertType);
        var result = await _aiService.AnalyzeEmergencyAsync(request, cancellationToken);
        
        if (result is null)
        {
            _logger.LogWarning("[Stage 5/5] AI emergency analysis returned null. Returning AI analysis unavailable.");
            return Ok(new EmergencyAnalysisResponse(false, null, "AI analysis unavailable"));
        }

        _logger.LogInformation("[Stage 5/5] Backend Controller returning response. Success={Success}, Classification={Classification}", result is not null, result.Classification);

        var studentId = GetStudentId();
        Guid? draftId = null;
        if (studentId != Guid.Empty)
        {
            draftId = await _alertService.CreateDraftAlertAsync(studentId, request, result, cancellationToken);
        }

        return Ok(new EmergencyAnalysisResponse(true, result, null, draftId));
    }

    private Guid GetStudentId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
               ?? User.FindFirstValue("sub");

        return Guid.TryParse(sub, out var id) ? id : Guid.Empty;
    }
}

