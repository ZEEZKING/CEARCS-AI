namespace CEARCS.Domain.Entities;

public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? UserId { get; set; }
    public string UserType { get; set; } = string.Empty;  
    public string Action { get; set; } = string.Empty;     
    public string EntityType { get; set; } = string.Empty; 
    public Guid? EntityId { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
