using CEARCS.Application.Features.Alerts.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace CEARCS.Infrastructure.Realtime;


[Authorize]
public class AlertHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var user = Context.User;

        if (user is null)
        {
            Context.Abort();
            return;
        }

        var role = user.FindFirst("role")?.Value;

        if (string.IsNullOrEmpty(role))
        {
            Context.Abort();
            return;
        }

        switch (role)
        {
            case "Admin":
                await Groups.AddToGroupAsync(Context.ConnectionId, "Admins");
                break;
            case "Student":
                await Groups.AddToGroupAsync(Context.ConnectionId, "Students");
                break;
            case "Faculty":
                await Groups.AddToGroupAsync(Context.ConnectionId, "FacultyKiosks");
                break;
            case "FireKiosk":
                await Groups.AddToGroupAsync(Context.ConnectionId, "FireKiosk");
                break;
            case "ClinicKiosk":
                await Groups.AddToGroupAsync(Context.ConnectionId, "ClinicKiosk");
                break;
            case "Kiosk":
                await Groups.AddToGroupAsync(Context.ConnectionId, "FacultyKiosks");
                break;
            default:
                Context.Abort();
                return;
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        // SignalR automatically removes connections from all groups on disconnect
        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>Client-invokable: admin acknowledges an alert via SignalR.</summary>
    [Authorize(Roles = "Admin")]
    public async Task AcknowledgeAlert(Guid alertId)
    {
        var alertService = Context.GetHttpContext()?.RequestServices.GetService(typeof(IAlertService)) as IAlertService;
        var sub = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
               ?? Context.User?.FindFirst("sub")?.Value
               ?? Context.UserIdentifier;

        if (alertService != null && Guid.TryParse(sub, out var adminId))
        {
            await alertService.AcknowledgeAlertAsync(alertId, adminId);
        }
        else
        {
            await Clients.Group("Admins").SendAsync("AlertAcknowledged", new
            {
                AlertId = alertId,
                AcknowledgedBy = Context.UserIdentifier,
                AcknowledgedAt = DateTime.UtcNow
            });
        }
    }
}
