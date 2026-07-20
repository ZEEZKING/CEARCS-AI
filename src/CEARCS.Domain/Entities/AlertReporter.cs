namespace CEARCS.Domain.Entities;

public class AlertReporter
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EmergencyAlertId { get; set; }
    public Guid StudentId { get; set; }
    public DateTime ReportedAt { get; set; } = DateTime.UtcNow;

    public EmergencyAlert EmergencyAlert { get; set; } = null!;
    public Student Student { get; set; } = null!;
}
