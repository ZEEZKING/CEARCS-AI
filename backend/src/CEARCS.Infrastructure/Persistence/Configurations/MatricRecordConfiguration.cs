using CEARCS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CEARCS.Infrastructure.Persistence.Configurations;

public class MatricRecordConfiguration : IEntityTypeConfiguration<MatricRecord>
{
    public void Configure(EntityTypeBuilder<MatricRecord> builder)
    {
        builder.HasKey(m => m.Id);

        builder.Property(m => m.Id)
            .HasColumnType("uuid")
            .ValueGeneratedOnAdd();

        builder.Property(m => m.MatricNumber)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(m => m.MatricNumber)
            .IsUnique();

        builder.Property(m => m.FullName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(m => m.Faculty)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(m => m.Department)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(m => m.Level)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(m => m.IsUsed)
            .IsRequired()
            .HasDefaultValue(false);

        builder.ToTable("MatricRecords");
    }
}
