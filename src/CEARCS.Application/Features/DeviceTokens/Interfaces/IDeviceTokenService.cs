using CEARCS.Application.Features.DeviceTokens.DTOs;

namespace CEARCS.Application.Features.DeviceTokens.Interfaces;

public interface IDeviceTokenService
{
    Task RegisterAsync(Guid studentId, RegisterDeviceTokenRequest request, CancellationToken cancellationToken = default);
    Task RemoveAsync(Guid studentId, string token, CancellationToken cancellationToken = default);
    Task<MyDeviceTokenResponse?> GetMyTokenAsync(Guid studentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminDeviceTokenResponse>> GetAllTokensAsync(CancellationToken cancellationToken = default);
}
