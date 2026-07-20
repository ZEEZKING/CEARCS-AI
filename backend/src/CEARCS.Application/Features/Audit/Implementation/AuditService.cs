using CEARCS.Application.Features.Audit.Interfaces;
using CEARCS.Application.Interfaces;
using CEARCS.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace CEARCS.Application.Features.Audit.Implementation;

public class AuditService : IAuditService
{
    private readonly IRepository<AuditLog> _auditRepository;
    private readonly ILogger<AuditService> _logger;

    public AuditService(
        IRepository<AuditLog> auditRepository,
        ILogger<AuditService> logger)
    {
        _auditRepository = auditRepository;
        _logger = logger;
    }

    public async Task LogAsync(
        string action,
        string entityType,
        Guid? entityId = null,
        Guid? userId = null,
        string userType = "System",
        string? description = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var entry = new AuditLog
            {
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                UserId = userId,
                UserType = userType,
                Description = description,
                CreatedAt = DateTime.UtcNow
            };

            await _auditRepository.AddAsync(entry, cancellationToken);
        }
        catch (Exception ex)
        {
            // Audit logging must never break the primary flow
            _logger.LogError(ex, "Failed to write audit log. Action={Action} EntityType={EntityType} EntityId={EntityId}",
                action, entityType, entityId);
        }
    }
}
