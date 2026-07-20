using CEARCS.Application.Features.Audit.Interfaces;
using CEARCS.Application.Features.Auth.DTOs;
using CEARCS.Application.Features.Auth.Interfaces;
using CEARCS.Application.Interfaces;
using CEARCS.Application.Settings;
using CEARCS.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace CEARCS.Application.Features.Auth.Implementation;

public class AuthService : IAuthService
{
    private readonly IRepository<Student> _studentRepository;
    private readonly IRepository<MatricRecord> _matricRepository;
    private readonly IRepository<DeviceToken> _deviceTokenRepository;
    private readonly JwtSettings _jwtSettings;
    private readonly IAuditService _auditService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IRepository<Student> studentRepository,
        IRepository<MatricRecord> matricRepository,
        IRepository<DeviceToken> deviceTokenRepository,
        IOptions<JwtSettings> jwtOptions,
        IAuditService auditService,
        ILogger<AuthService> logger)
    {
        _studentRepository = studentRepository;
        _matricRepository = matricRepository;
        _deviceTokenRepository = deviceTokenRepository;
        _jwtSettings = jwtOptions.Value;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task RegisterStudentAsync(RegisterStudentRequest request, CancellationToken cancellationToken = default)
    {
        
        var matricRecord = await _matricRepository.GetBySpecAsync(
            m => m.MatricNumber == request.MatricNumber && !m.IsUsed, cancellationToken);

        if (matricRecord is null)
            throw new InvalidOperationException("Matric number not found or already registered.");

        if (await _studentRepository.ExistsAsync(s => s.Email == request.Email, cancellationToken))
            throw new InvalidOperationException("A student with this email is already registered.");

        if (await _studentRepository.ExistsAsync(s => s.MatricNumber == request.MatricNumber, cancellationToken))
            throw new InvalidOperationException("Matric number is already registered.");

        var student = new Student
        {
            MatricNumber = request.MatricNumber,
            FullName = request.FullName,
            Email = request.Email,
            PhoneNumber = request.PhoneNumber,
            TelegramUsername = string.IsNullOrWhiteSpace(request.TelegramUsername)
                ? null
                : request.TelegramUsername.Trim().TrimStart('@'),
            TelegramChatId = request.TelegramChatId.HasValue && request.TelegramChatId.Value > 0
                ? request.TelegramChatId.Value
                : null,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            IsActive = true
        };

        await _studentRepository.AddAsync(student, cancellationToken);

        matricRecord.IsUsed = true;
        await _matricRepository.UpdateAsync(matricRecord, cancellationToken);

        await _auditService.LogAsync(AuditActions.UserRegistered, "Student",
            entityId: student.Id, userId: student.Id, userType: "Student",
            description: $"Student registered: {student.MatricNumber}",
            cancellationToken: cancellationToken);
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var student = await _studentRepository.GetBySpecAsync(
            s => s.MatricNumber == request.MatricNumber && s.IsActive, cancellationToken);

        if (student is null || !BCrypt.Net.BCrypt.Verify(request.Password, student.PasswordHash))
            throw new UnauthorizedAccessException("Invalid matric number or password.");

        var expiry = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpiryMinutes);
        var token = GenerateJwtToken(student, expiry);

        await _auditService.LogAsync(AuditActions.UserLogin, "Student",
            entityId: student.Id, userId: student.Id, userType: "Student",
            description: $"Student login: {student.MatricNumber}",
            cancellationToken: cancellationToken);

        return new LoginResponse(token, student.FullName, student.MatricNumber, expiry);
    }

    public async Task<StudentProfileResponse> GetStudentProfileAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        var student = await _studentRepository.GetAsync(studentId, cancellationToken)
            ?? throw new KeyNotFoundException("Student not found.");

        var matricRecord = await _matricRepository.GetBySpecAsync(
            m => m.MatricNumber == student.MatricNumber, cancellationToken);

        var deviceTokens = await _deviceTokenRepository.GetAllBySpecAsync(
            dt => dt.StudentId == studentId, cancellationToken);

        var latestToken = deviceTokens.OrderByDescending(t => t.CreatedAt).FirstOrDefault();
        bool hasDeviceToken = latestToken is not null;
        bool isPushEnabled = hasDeviceToken;
        string? currentPlatform = latestToken?.Platform;
        bool isTelegramLinked = (student.TelegramChatId.HasValue && student.TelegramChatId.Value > 0) || !string.IsNullOrWhiteSpace(student.TelegramUsername);

        return new StudentProfileResponse(
            student.Id,
            student.Id,
            student.FullName,
            student.MatricNumber,
            student.Email,
            student.PhoneNumber,
            student.TelegramUsername,
            student.TelegramChatId,
            matricRecord?.Faculty ?? "",
            matricRecord?.Department ?? "",
            matricRecord?.Level ?? "",
            student.CreatedAt,
            student.CreatedAt,
            student.IsActive ? "Active" : "Inactive",
            student.IsActive,
            isTelegramLinked,
            isPushEnabled,
            hasDeviceToken,
            currentPlatform
        );
    }

    public async Task LinkTelegramAsync(Guid studentId, long chatId, string? telegramUsername = null, CancellationToken cancellationToken = default)
    {
        var student = await _studentRepository.GetAsync(studentId, cancellationToken)
            ?? throw new KeyNotFoundException("Student not found.");

        student.TelegramChatId = chatId;
        if (!string.IsNullOrWhiteSpace(telegramUsername))
        {
            student.TelegramUsername = telegramUsername.Trim().TrimStart('@');
        }
        student.UpdatedAt = DateTime.UtcNow;
        await _studentRepository.UpdateAsync(student, cancellationToken);

        _logger.LogInformation("Telegram ChatId {ChatId} linked to student {StudentId}.", chatId, studentId);
    }

    public async Task UnlinkTelegramAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        var student = await _studentRepository.GetAsync(studentId, cancellationToken)
            ?? throw new KeyNotFoundException("Student not found.");

        student.TelegramChatId = null;
        student.TelegramUsername = null;
        student.UpdatedAt = DateTime.UtcNow;
        await _studentRepository.UpdateAsync(student, cancellationToken);

        _logger.LogInformation("Telegram account unlinked from student {StudentId}.", studentId);
    }

    private string GenerateJwtToken(Student student, DateTime expiry)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Sub] = student.Id.ToString(),
            [JwtRegisteredClaimNames.Email] = student.Email,
            ["matricNumber"] = student.MatricNumber,
            ["fullName"] = student.FullName,
            ["role"] = "Student",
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
