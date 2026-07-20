namespace CEARCS.Application.Features.Audit.Interfaces;

public interface IAuditService
{
    /// <summary>
    /// Appends an audit log entry asynchronously.
    /// Fire-and-forget safe — failures are logged but do not throw.
    /// </summary>
    Task LogAsync(
        string action,
        string entityType,
        Guid? entityId = null,
        Guid? userId = null,
        string userType = "System",
        string? description = null,
        CancellationToken cancellationToken = default);
}

/// <summary>Strongly-typed action constants — prevents magic strings across the codebase.</summary>
public static class AuditActions
{
    public const string UserRegistered = "UserRegistered";
    public const string UserLogin = "UserLogin";
    public const string AlertCreated = "AlertCreated";
    public const string AlertMerged = "AlertMerged";
    public const string AlertAcknowledged = "AlertAcknowledged";
    public const string AlertBroadcasted = "AlertBroadcasted";
    public const string AlertAutoEscalated = "AlertAutoEscalated";
    public const string AlertResolved = "AlertResolved";
    public const string AlertClosed = "AlertClosed";
    public const string MatricUpload = "MatricUpload";
}
