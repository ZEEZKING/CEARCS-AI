using CEARCS.Application.Features.Admin.DTOs;

namespace CEARCS.Application.Features.Admin.Interfaces;

public interface IAdminDashboardService
{
    Task<DashboardResponse> GetDashboardAsync(CancellationToken cancellationToken = default);
}
