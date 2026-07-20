using CEARCS.Application.Features.Alerts.DTOs;
using CEARCS.Application.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace CEARCS.Infrastructure.Realtime;


public class AlertHubNotifier : IAlertHubNotifier
{
    private readonly IHubContext<AlertHub> _hubContext;

    public AlertHubNotifier(IHubContext<AlertHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task NotifyAdminsNewAlertAsync(AlertResponse alert, CancellationToken cancellationToken = default)
    {
        await _hubContext.Clients.Group("Admins")
            .SendAsync("NewEmergencyAlert", alert, cancellationToken);
    }

    public async Task BroadcastToGroupAsync(
        string groupName,
        string method,
        object payload,
        CancellationToken cancellationToken = default)
    {
        await _hubContext.Clients.Group(groupName)
            .SendAsync(method, payload, cancellationToken);
    }
}
