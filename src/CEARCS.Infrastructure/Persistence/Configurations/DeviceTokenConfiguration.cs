using CEARCS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CEARCS.Infrastructure.Persistence.Configurations;

public class DeviceTokenConfiguration : IEntityTypeConfiguration<DeviceToken>
{
    public void Configure(EntityTypeBuilder<DeviceToken> builder)
    {
        builder.HasKey(d => d.Id);

        builder.Property(d => d.Id)
            .HasColumnType("uuid")
            .ValueGeneratedOnAdd();

        builder.Property(d => d.StudentId)
            .IsRequired()
            .HasColumnType("uuid");

        builder.Property(d => d.Token)
            .IsRequired()
            .HasMaxLength(512);

        builder.Property(d => d.Platform)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(d => d.CreatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.HasOne(d => d.Student)
            .WithMany(s => s.DeviceTokens)
            .HasForeignKey(d => d.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Token must be unique across all students (a physical device = one token)
        builder.HasIndex(d => d.Token)
            .IsUnique();

        // Index for querying tokens by student
        builder.HasIndex(d => d.StudentId);

        builder.ToTable("DeviceTokens");
    }
}
