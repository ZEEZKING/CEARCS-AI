using CEARCS.Application.Features.Audit.Interfaces;
using CEARCS.Application.Features.Auth.DTOs;
using CEARCS.Application.Features.Auth.Interfaces;
using CEARCS.Application.Interfaces;
using CEARCS.Application.Settings;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using AdminEntity = CEARCS.Domain.Entities.Admin;

namespace CEARCS.Application.Features.Auth.Implementation;

public class AdminAuthService : IAdminAuthService
{
    private readonly IRepository<AdminEntity> _adminRepository;
    private readonly JwtSettings _jwtSettings;
    private readonly IAuditService _auditService;

    public AdminAuthService(
        IRepository<AdminEntity> adminRepository,
        IOptions<JwtSettings> jwtOptions,
        IAuditService auditService)
    {
        _adminRepository = adminRepository;
        _jwtSettings = jwtOptions.Value;
        _auditService = auditService;
    }

    public async Task<AdminLoginResponse> LoginAsync(AdminLoginRequest request, CancellationToken cancellationToken = default)
    {
        var admin = await _adminRepository.GetBySpecAsync(
            a => a.Username == request.Username && a.IsActive, cancellationToken);

        if (admin is null || !BCrypt.Net.BCrypt.Verify(request.Password, admin.PasswordHash))
            throw new UnauthorizedAccessException("Invalid username or password.");

        var expiry = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpiryMinutes);
        var token = GenerateJwtToken(admin, expiry);

        await _auditService.LogAsync(AuditActions.UserLogin, "Admin",
            entityId: admin.Id, userId: admin.Id, userType: "Admin",
            description: $"Admin login: {admin.Username} (Role: {admin.Role})",
            cancellationToken: cancellationToken);

        return new AdminLoginResponse(token, admin.Username, admin.Role.ToString(), expiry);
    }

    private string GenerateJwtToken(AdminEntity admin, DateTime expiry)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Sub] = admin.Id.ToString(),
            ["username"] = admin.Username,
            ["role"] = admin.Role.ToString(),
            [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString()
        };

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _jwtSettings.Issuer,
            Audience = _jwtSettings.Audience,
            Claims = claims,
            Expires = expiry,
            SigningCredentials = credentials
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
