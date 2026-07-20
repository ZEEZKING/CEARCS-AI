using CEARCS.Application.Features.DeviceTokens.DTOs;
using CEARCS.Application.Features.DeviceTokens.Interfaces;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CEARCS.Web.Controllers;

[ApiController]
[Route("api/device-tokens")]
[Authorize]
public class DeviceTokensController : ControllerBase
{
    private readonly IDeviceTokenService _deviceTokenService;
    private readonly IValidator<RegisterDeviceTokenRequest> _validator;

    public DeviceTokensController(
        IDeviceTokenService deviceTokenService,
        IValidator<RegisterDeviceTokenRequest> validator)
    {
        _deviceTokenService = deviceTokenService;
        _validator = validator;
    }

    /// <summary>Register or update a device push notification token for the authenticated student.</summary>
    [HttpPost]
    [Authorize(Roles = "Student")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterDeviceTokenRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await _validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => e.ErrorMessage));

        var studentId = GetStudentId();
        if (studentId == Guid.Empty)
            return Unauthorized(new { message = "Invalid token." });

        try
        {
            await _deviceTokenService.RegisterAsync(studentId, request, cancellationToken);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>Remove a device token when a student logs out or unregisters.</summary>
    [HttpDelete("{token}")]
    [Authorize(Roles = "Student")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Remove(string token, CancellationToken cancellationToken)
    {
        var studentId = GetStudentId();
        if (studentId == Guid.Empty)
            return Unauthorized(new { message = "Invalid token." });

        try
        {
            await _deviceTokenService.RemoveAsync(studentId, token, cancellationToken);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    /// <summary>Get the registered device token for the currently authenticated student.</summary>
    [HttpGet("me")]
    [Authorize(Roles = "Student")]
    [ProducesResponseType(typeof(MyDeviceTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyToken(CancellationToken cancellationToken)
    {
        var studentId = GetStudentId();
        if (studentId == Guid.Empty)
            return Unauthorized(new { message = "Invalid token." });

        var token = await _deviceTokenService.GetMyTokenAsync(studentId, cancellationToken);
        if (token is null)
            return NotFound(new { message = "No registered device token found." });

        return Ok(token);
    }

    /// <summary>Get all registered device tokens across all students (Admin only).</summary>
    [HttpGet]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(IEnumerable<AdminDeviceTokenResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllTokens(CancellationToken cancellationToken)
    {
        var tokens = await _deviceTokenService.GetAllTokensAsync(cancellationToken);
        return Ok(tokens);
    }

    private Guid GetStudentId()
    {
        var sub = User.FindFirstValue("sub")
               ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(sub, out var id) ? id : Guid.Empty;
    }
}
