using CEARCS.Domain.Entities.Common;

namespace CEARCS.Domain.Entities;

public class Student : BaseEntity
{
    public string MatricNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? TelegramUsername { get; set; }
    public long? TelegramChatId { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<EmergencyAlert> EmergencyAlerts { get; set; } = [];
    public ICollection<AlertReporter> AlertReporters { get; set; } = [];
    public ICollection<DeviceToken> DeviceTokens { get; set; } = [];
}
