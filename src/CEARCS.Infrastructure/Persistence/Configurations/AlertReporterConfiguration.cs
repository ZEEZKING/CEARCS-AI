using CEARCS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CEARCS.Infrastructure.Persistence.Configurations;

public class AlertReporterConfiguration : IEntityTypeConfiguration<AlertReporter>
{
    public void Configure(EntityTypeBuilder<AlertReporter> builder)
    {
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id)
            .HasColumnType("uuid")
            .ValueGeneratedOnAdd();

        builder.Property(r => r.EmergencyAlertId)
            .IsRequired()
            .HasColumnType("uuid");

        builder.Property(r => r.StudentId)
            .IsRequired()
            .HasColumnType("uuid");

        builder.Property(r => r.ReportedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        // Prevent duplicate reports from the same student on the same alert
        builder.HasIndex(r => new { r.EmergencyAlertId, r.StudentId })
            .IsUnique();

        builder.HasOne(r => r.EmergencyAlert)
            .WithMany(a => a.AlertReporters)
            .HasForeignKey(r => r.EmergencyAlertId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.Student)
            .WithMany(s => s.AlertReporters)
            .HasForeignKey(r => r.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable("AlertReporters");
    }
}
