using CEARCS.Application.Features.Auth.DTOs;

namespace CEARCS.Application.Features.Auth.Interfaces;

public interface IAdminAuthService
{
    Task<AdminLoginResponse> LoginAsync(AdminLoginRequest request, CancellationToken cancellationToken = default);
}
