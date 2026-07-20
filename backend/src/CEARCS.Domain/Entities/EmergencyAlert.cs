using CEARCS.Domain.Entities.Common;
using CEARCS.Domain.Enums;

namespace CEARCS.Domain.Entities;

public class EmergencyAlert : BaseEntity
{
    public Guid StudentId { get; set; }
    public AlertType AlertType { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public AlertStatus AlertStatus { get; set; } = AlertStatus.Pending;
    public double ConfidenceScore { get; set; } = 1.0;
    public DateTime AdminResponseDeadline { get; set; }
    public DateTime LastReportedAt { get; set; } = DateTime.UtcNow;

    public Student Student { get; set; } = null!;
    public AlertAnalysis? AlertAnalysis { get; set; }
    public ICollection<AlertReporter> AlertReporters { get; set; } = new List<AlertReporter>();
    public ICollection<BroadcastAction> BroadcastActions { get; set; } = new List<BroadcastAction>();
}
