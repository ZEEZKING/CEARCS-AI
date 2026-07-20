using CEARCS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CEARCS.Infrastructure.Persistence.Configurations;

public class BroadcastActionConfiguration : IEntityTypeConfiguration<BroadcastAction>
{
    public void Configure(EntityTypeBuilder<BroadcastAction> builder)
    {
        builder.HasKey(b => b.Id);

        builder.Property(b => b.Id)
            .HasColumnType("uuid")
            .ValueGeneratedOnAdd();

        builder.Property(b => b.EmergencyAlertId)
            .IsRequired()
            .HasColumnType("uuid");

        builder.Property(b => b.AdminId)
            .IsRequired()
            .HasColumnType("uuid");

        builder.Property(b => b.AlertType)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(b => b.BroadcastedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.HasOne(b => b.EmergencyAlert)
            .WithMany(a => a.BroadcastActions)
            .HasForeignKey(b => b.EmergencyAlertId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(b => b.Admin)
            .WithMany(a => a.BroadcastActions)
            .HasForeignKey(b => b.AdminId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable("BroadcastActions");
    }
}
