using CEARCS.Application.Features.DeviceTokens.DTOs;
using CEARCS.Application.Features.DeviceTokens.Interfaces;
using CEARCS.Application.Interfaces;
using CEARCS.Domain.Entities;

namespace CEARCS.Application.Features.DeviceTokens.Implementation;

public class DeviceTokenService : IDeviceTokenService
{
    private readonly IRepository<DeviceToken> _tokenRepository;
    private readonly IRepository<Student> _studentRepository;

    public DeviceTokenService(
        IRepository<DeviceToken> tokenRepository,
        IRepository<Student> studentRepository)
    {
        _tokenRepository = tokenRepository;
        _studentRepository = studentRepository;
    }

    public async Task RegisterAsync(Guid studentId, RegisterDeviceTokenRequest request, CancellationToken cancellationToken = default)
    {
        var student = await _studentRepository.GetAsync(studentId, cancellationToken)
            ?? throw new InvalidOperationException("Student not found.");

        if (!student.IsActive)
            throw new InvalidOperationException("Student account is inactive.");

        // Prevent duplicate — token is globally unique (one physical device)
        var existing = await _tokenRepository.GetBySpecAsync(
            t => t.Token == request.Token,
            cancellationToken);

        if (existing is not null)
        {
            // If already registered to this student, silently succeed
            if (existing.StudentId == studentId)
                return;

            // Token registered to a different student — reassign it (device changed hands)
            existing.StudentId = studentId;
            existing.Platform = request.Platform.ToLowerInvariant();
            existing.CreatedAt = DateTime.UtcNow;
            await _tokenRepository.UpdateAsync(existing, cancellationToken);
            return;
        }

        var token = new DeviceToken
        {
            StudentId = studentId,
            Token = request.Token,
            Platform = request.Platform.ToLowerInvariant(),
            CreatedAt = DateTime.UtcNow
        };

        await _tokenRepository.AddAsync(token, cancellationToken);
    }

    public async Task RemoveAsync(Guid studentId, string token, CancellationToken cancellationToken = default)
    {
        var deviceToken = await _tokenRepository.GetBySpecAsync(
            t => t.Token == token && t.StudentId == studentId,
            cancellationToken);

        if (deviceToken is null)
            throw new KeyNotFoundException("Token not found for this student.");

        await _tokenRepository.DeleteAsync(deviceToken, cancellationToken);
    }

    public async Task<MyDeviceTokenResponse?> GetMyTokenAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        var tokens = await _tokenRepository.GetAllBySpecAsync(t => t.StudentId == studentId, cancellationToken);
        var latest = tokens.OrderByDescending(t => t.CreatedAt).FirstOrDefault();
        if (latest is null)
            return null;

        return new MyDeviceTokenResponse(latest.Token, latest.Platform, latest.CreatedAt);
    }

    public async Task<IReadOnlyList<AdminDeviceTokenResponse>> GetAllTokensAsync(CancellationToken cancellationToken = default)
    {
        var tokens = await _tokenRepository.GetAllAsync(cancellationToken);
        var result = new List<AdminDeviceTokenResponse>();

        foreach (var token in tokens)
        {
            var student = await _studentRepository.GetAsync(token.StudentId, cancellationToken);
            result.Add(new AdminDeviceTokenResponse(
                student?.FullName ?? "Unknown",
                student?.MatricNumber ?? "Unknown",
                token.Platform,
                token.CreatedAt,
                token.CreatedAt
            ));
        }

        return [.. result.OrderByDescending(t => t.LastUpdated)];
    }
}
