using CEARCS.Application.Features.Admin.DTOs;

namespace CEARCS.Application.Features.Admin.Interfaces;

public interface IAdminBroadcastService
{
    Task BroadcastAsync(Guid adminId, BroadcastAlertRequest request, CancellationToken cancellationToken = default);
}