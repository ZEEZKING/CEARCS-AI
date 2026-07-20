using CEARCS.Application.Features.Alerts.DTOs;

namespace CEARCS.Application.Features.Admin.DTOs;

public record DashboardResponse(
    int TotalAlerts,
    int PendingAlerts,
    int AcknowledgedAlerts,
    int BroadcastedAlerts,
    int AutoEscalatedAlerts,
    int ResolvedAlerts,
    int ClosedAlerts,
    int FireAlertsToday,
    int MedicalAlertsToday,
    int SecurityAlertsToday,
    int ActiveAlerts,
    IReadOnlyList<AlertResponse> RecentAlerts
);
