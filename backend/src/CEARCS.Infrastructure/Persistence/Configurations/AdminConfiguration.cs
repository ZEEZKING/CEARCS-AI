using CEARCS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CEARCS.Infrastructure.Persistence.Configurations;

public class AdminConfiguration : IEntityTypeConfiguration<Admin>
{
    public void Configure(EntityTypeBuilder<Admin> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .HasColumnType("uuid")
            .ValueGeneratedOnAdd();

        builder.Property(a => a.Username)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasIndex(a => a.Username)
            .IsUnique();

        builder.Property(a => a.PasswordHash)
            .IsRequired();

        builder.Property(a => a.Role)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(a => a.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(a => a.CreatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.Property(a => a.UpdatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.HasMany(a => a.BroadcastActions)
            .WithOne(b => b.Admin)
            .HasForeignKey(b => b.AdminId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable("Admins");
    }
}
