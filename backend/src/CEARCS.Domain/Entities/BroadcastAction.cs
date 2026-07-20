using CEARCS.Domain.Enums;

namespace CEARCS.Domain.Entities;

public class BroadcastAction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EmergencyAlertId { get; set; }
    public Guid AdminId { get; set; }
    public AlertType AlertType { get; set; }
    public DateTime BroadcastedAt { get; set; } = DateTime.UtcNow;

    public EmergencyAlert EmergencyAlert { get; set; } = null!;
    public Admin Admin { get; set; } = null!;
}
