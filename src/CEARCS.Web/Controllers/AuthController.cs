using CEARCS.Application.Features.Auth.DTOs;
using CEARCS.Application.Features.Auth.Interfaces;
using CEARCS.Web.RateLimiting;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace CEARCS.Web.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IAdminAuthService _adminAuthService;
    private readonly ITelegramLinkingService _telegramLinkingService;
    private readonly IValidator<RegisterStudentRequest> _registerValidator;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly IValidator<AdminLoginRequest> _adminLoginValidator;

    public AuthController(
        IAuthService authService,
        IAdminAuthService adminAuthService,
        ITelegramLinkingService telegramLinkingService,
        IValidator<RegisterStudentRequest> registerValidator,
        IValidator<LoginRequest> loginValidator,
        IValidator<AdminLoginRequest> adminLoginValidator)
    {
        _authService = authService;
        _adminAuthService = adminAuthService;
        _telegramLinkingService = telegramLinkingService;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _adminLoginValidator = adminLoginValidator;
    }

    /// <summary>Register a new student using a verified matric number.</summary>
    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterStudentRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await _registerValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => e.ErrorMessage));

        try
        {
            await _authService.RegisterStudentAsync(request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, new { message = "Registration successful." });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    /// <summary>Authenticate a student and receive a JWT token.</summary>
    [HttpPost("login")]
    [EnableRateLimiting(RateLimitingExtensions.StudentLoginPolicy)]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await _loginValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => e.ErrorMessage));

        try
        {
            var response = await _authService.LoginAsync(request, cancellationToken);
            return Ok(response);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    /// <summary>Authenticate an admin/faculty/kiosk user and receive a JWT token.</summary>
    [HttpPost("admin/login")]
    [EnableRateLimiting(RateLimitingExtensions.AdminLoginPolicy)]
    [ProducesResponseType(typeof(AdminLoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> AdminLogin(
        [FromBody] AdminLoginRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await _adminLoginValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => e.ErrorMessage));

        try
        {
            var response = await _adminAuthService.LoginAsync(request, cancellationToken);
            return Ok(response);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Returns the Telegram deep-link linking URL and one-time token for the authenticated student.
    /// </summary>
    [HttpGet("telegram-link-url")]
    [Authorize(Roles = "Student")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult GetTelegramLinkUrl()
    {
        var studentId = GetCurrentUserId();
        if (studentId == Guid.Empty)
            return Unauthorized(new { message = "Invalid token." });

        var url = _telegramLinkingService.GetDeepLinkUrl(studentId);
        return Ok(new { url, message = "Open this link in Telegram and tap START to automatically link your account." });
    }

    /// <summary>
    /// Link or obtain linking information for Telegram.
    /// </summary>
    [HttpPost("link-telegram")]
    [Authorize(Roles = "Student")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> LinkTelegram(
        [FromBody] LinkTelegramRequest request,
        CancellationToken cancellationToken)
    {
        var studentId = GetCurrentUserId();
        if (studentId == Guid.Empty)
            return Unauthorized(new { message = "Invalid token." });

        if (request == null || request.ChatId <= 0)
        {
            var url = _telegramLinkingService.GetDeepLinkUrl(studentId);
            return Ok(new { url, message = "Open this link in Telegram and tap START to automatically link your account." });
        }

        try
        {
            await _authService.LinkTelegramAsync(studentId, request.ChatId, request.TelegramUsername ?? request.Username, cancellationToken);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Unlink Telegram account from the authenticated student account.
    /// </summary>
    [HttpPost("unlink-telegram")]
    [HttpDelete("link-telegram")]
    [Authorize(Roles = "Student")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UnlinkTelegram(CancellationToken cancellationToken)
    {
        var studentId = GetCurrentUserId();
        if (studentId == Guid.Empty)
            return Unauthorized(new { message = "Invalid token." });

        try
        {
            await _authService.UnlinkTelegramAsync(studentId, cancellationToken);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Get the profile information of the currently authenticated student.
    /// </summary>
    [HttpGet("me")]
    [HttpGet("profile")]
    [Authorize(Roles = "Student")]
    [ProducesResponseType(typeof(StudentProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProfile(CancellationToken cancellationToken)
    {
        var studentId = GetCurrentUserId();
        if (studentId == Guid.Empty)
            return Unauthorized(new { message = "Invalid token." });

        try
        {
            var profile = await _authService.GetStudentProfileAsync(studentId, cancellationToken);
            return Ok(profile);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    private Guid GetCurrentUserId()
    {
        var sub = User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(sub, out var id) ? id : Guid.Empty;
    }
}