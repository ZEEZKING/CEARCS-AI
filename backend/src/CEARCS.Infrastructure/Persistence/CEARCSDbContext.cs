using CEARCS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CEARCS.Infrastructure.Persistence;

public class CEARCSDbContext : DbContext
{
    public CEARCSDbContext(DbContextOptions<CEARCSDbContext> options) : base(options) { }

    public DbSet<Student> Students => Set<Student>();
    public DbSet<Admin> Admins => Set<Admin>();
    public DbSet<EmergencyAlert> EmergencyAlerts => Set<EmergencyAlert>();
    public DbSet<AlertAnalysis> AlertAnalyses => Set<AlertAnalysis>();
    public DbSet<AlertReporter> AlertReporters => Set<AlertReporter>();
    public DbSet<BroadcastAction> BroadcastActions => Set<BroadcastAction>();
    public DbSet<MatricRecord> MatricRecords => Set<MatricRecord>();
    public DbSet<DeviceToken> DeviceTokens => Set<DeviceToken>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CEARCSDbContext).Assembly);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Automatically update UpdatedAt for BaseEntity descendants
        foreach (var entry in ChangeTracker.Entries<Domain.Entities.Common.BaseEntity>())
        {
            if (entry.State == EntityState.Modified)
                entry.Entity.UpdatedAt = DateTime.UtcNow;
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
