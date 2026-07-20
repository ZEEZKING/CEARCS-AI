using CEARCS.Application.Features.Alerts.DTOs;
using CEARCS.Application.Features.Alerts.Interfaces;
using CEARCS.Web.RateLimiting;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace CEARCS.Web.Controllers;

[ApiController]
[Route("api/alerts")]
[Authorize]
public class AlertController : ControllerBase
{
    private readonly IAlertService _alertService;
    private readonly IValidator<CreateAlertRequest> _createValidator;

    public AlertController(
        IAlertService alertService,
        IValidator<CreateAlertRequest> createValidator)
    {
        _alertService = alertService;
        _createValidator = createValidator;
    }

    /// <summary>Create a new emergency alert (student must be authenticated).</summary>
    [HttpPost]
    [Authorize(Roles = "Student")]
    [EnableRateLimiting(RateLimitingExtensions.AlertCreationPolicy)]
    [ProducesResponseType(typeof(AlertResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateAlert(
        [FromBody] CreateAlertRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => e.ErrorMessage));

        var studentId = GetStudentId();
        if (studentId == Guid.Empty)
            return Unauthorized(new { message = "Invalid token." });

        try
        {
            var alert = await _alertService.CreateAlertAsync(studentId, request, cancellationToken);
            return CreatedAtAction(nameof(GetAlertById), new { id = alert.Id }, alert);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>Get all emergency alerts (admin view).</summary>
    [HttpGet]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(IReadOnlyList<AlertResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllAlerts(CancellationToken cancellationToken)
    {
        var alerts = await _alertService.GetAllAlertsAsync(cancellationToken);
        return Ok(alerts);
    }

    /// <summary>Get details of a specific alert by ID.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(AlertDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAlertById(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var alert = await _alertService.GetAlertByIdAsync(id, cancellationToken);
            return Ok(alert);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    /// <summary>Admin acknowledges a pending alert, stopping the auto-escalation countdown.</summary>
    [HttpPost("{id:guid}/acknowledge")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AcknowledgeAlert(Guid id, CancellationToken cancellationToken)
    {
        var adminId = GetAdminId();
        if (adminId == Guid.Empty)
            return Unauthorized(new { message = "Invalid token." });

        try
        {
            await _alertService.AcknowledgeAlertAsync(id, adminId, cancellationToken);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>Admin resolves an alert (Pending/Acknowledged/Broadcasted/AutoEscalated → Resolved).</summary>
    [HttpPost("{id:guid}/resolve")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResolveAlert(Guid id, CancellationToken cancellationToken)
    {
        var adminId = GetAdminId();
        if (adminId == Guid.Empty)
            return Unauthorized(new { message = "Invalid token." });

        try
        {
            await _alertService.ResolveAlertAsync(id, adminId, cancellationToken);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>Admin closes a resolved alert (Resolved → Closed). Closed is terminal.</summary>
    [HttpPost("{id:guid}/close")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CloseAlert(Guid id, CancellationToken cancellationToken)
    {
        var adminId = GetAdminId();
        if (adminId == Guid.Empty)
            return Unauthorized(new { message = "Invalid token." });

        try
        {
            await _alertService.CloseAlertAsync(id, adminId, cancellationToken);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    private Guid GetStudentId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
               ?? User.FindFirstValue("sub");

        return Guid.TryParse(sub, out var id) ? id : Guid.Empty;
    }

    private Guid GetAdminId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
               ?? User.FindFirstValue("sub");

        return Guid.TryParse(sub, out var id) ? id : Guid.Empty;
    }
}
