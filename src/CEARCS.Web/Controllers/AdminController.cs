using CEARCS.Application.Features.Admin.DTOs;
using CEARCS.Application.Features.Admin.Interfaces;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CEARCS.Web.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController(
    IAdminBroadcastService broadcastService,
    IAdminDashboardService dashboardService,
    IValidator<BroadcastAlertRequest> broadcastValidator) : ControllerBase
{
    private readonly IAdminBroadcastService _broadcastService = broadcastService;
    private readonly IAdminDashboardService _dashboardService = dashboardService;
    private readonly IValidator<BroadcastAlertRequest> _broadcastValidator = broadcastValidator;

    /// <summary>
    /// Admin manually broadcasts an emergency alert to the appropriate groups.
    /// Fire → Faculty/FireKiosk/Students | Security → Faculty/Students | Medical → ClinicKiosk only.
    /// </summary>
    [HttpPost("broadcast")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Broadcast(
        [FromBody] BroadcastAlertRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await _broadcastValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => e.ErrorMessage));

        var adminId = GetAdminId();
        if (adminId == Guid.Empty)
            return Unauthorized(new { message = "Invalid token." });

        try
        {
            await _broadcastService.BroadcastAsync(adminId, request, cancellationToken);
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

    /// <summary>Returns admin dashboard statistics including counts and recent alerts.</summary>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(DashboardResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Dashboard(CancellationToken cancellationToken)
    {
        var dashboard = await _dashboardService.GetDashboardAsync(cancellationToken);
        return Ok(dashboard);
    }

    private Guid GetAdminId()
    {
        var sub = User.FindFirstValue("sub")
               ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(sub, out var id) ? id : Guid.Empty;
    }
}
