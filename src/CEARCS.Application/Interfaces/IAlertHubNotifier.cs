using CEARCS.Application.Features.Alerts.DTOs;

namespace CEARCS.Application.Interfaces;


public interface IAlertHubNotifier
{
    Task NotifyAdminsNewAlertAsync(AlertResponse alert, CancellationToken cancellationToken = default);
    Task BroadcastToGroupAsync(string groupName, string method, object payload, CancellationToken cancellationToken = default);
}
