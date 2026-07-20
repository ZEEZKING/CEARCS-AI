using CEARCS.Domain.Entities.Common;
using CEARCS.Domain.Enums;

namespace CEARCS.Domain.Entities;

public class Admin : BaseEntity
{
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<BroadcastAction> BroadcastActions { get; set; } = new List<BroadcastAction>();
}
