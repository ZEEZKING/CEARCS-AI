using CEARCS.Application.Features.Auth.DTOs;

namespace CEARCS.Application.Features.Auth.Interfaces;

public interface IAuthService
{
    Task RegisterStudentAsync(RegisterStudentRequest request, CancellationToken cancellationToken = default);
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<StudentProfileResponse> GetStudentProfileAsync(Guid studentId, CancellationToken cancellationToken = default);
    Task LinkTelegramAsync(Guid studentId, long chatId, string? telegramUsername = null, CancellationToken cancellationToken = default);
    Task UnlinkTelegramAsync(Guid studentId, CancellationToken cancellationToken = default);
}
