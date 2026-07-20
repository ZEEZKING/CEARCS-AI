using CEARCS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CEARCS.Infrastructure.Persistence.Configurations;

public class EmergencyAlertConfiguration : IEntityTypeConfiguration<EmergencyAlert>
{
    public void Configure(EntityTypeBuilder<EmergencyAlert> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .HasColumnType("uuid")
            .ValueGeneratedOnAdd();

        builder.Property(a => a.StudentId)
            .IsRequired()
            .HasColumnType("uuid");

        builder.Property(a => a.AlertType)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(a => a.Latitude)
            .IsRequired()
            .HasColumnType("double precision");

        builder.Property(a => a.Longitude)
            .IsRequired()
            .HasColumnType("double precision");

        builder.Property(a => a.AlertStatus)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(a => a.ConfidenceScore)
            .IsRequired()
            .HasColumnType("double precision")
            .HasDefaultValue(1.0);

        builder.Property(a => a.AdminResponseDeadline)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.Property(a => a.LastReportedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.Property(a => a.CreatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.Property(a => a.UpdatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.HasOne(a => a.Student)
            .WithMany(s => s.EmergencyAlerts)
            .HasForeignKey(a => a.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(a => a.AlertReporters)
            .WithOne(r => r.EmergencyAlert)
            .HasForeignKey(r => r.EmergencyAlertId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(a => a.BroadcastActions)
            .WithOne(b => b.EmergencyAlert)
            .HasForeignKey(b => b.EmergencyAlertId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes for common query patterns
        builder.HasIndex(a => a.StudentId);
        builder.HasIndex(a => a.AlertType);
        builder.HasIndex(a => a.AlertStatus);
        builder.HasIndex(a => a.CreatedAt);
        builder.HasIndex(a => new { a.Latitude, a.Longitude });
        // Compound index for escalation worker query (status + deadline)
        builder.HasIndex(a => new { a.AlertStatus, a.AdminResponseDeadline });

        builder.ToTable("EmergencyAlerts");
    }
}
