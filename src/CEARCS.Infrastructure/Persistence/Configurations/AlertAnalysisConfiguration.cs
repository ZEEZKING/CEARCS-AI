using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using CEARCS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CEARCS.Infrastructure.Persistence.Configurations;

public class AlertAnalysisConfiguration : IEntityTypeConfiguration<AlertAnalysis>
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.General);

    public void Configure(EntityTypeBuilder<AlertAnalysis> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .HasColumnType("uuid")
            .ValueGeneratedOnAdd();

        builder.Property(a => a.EmergencyAlertId)
            .IsRequired()
            .HasColumnType("uuid");

        builder.Property(a => a.Classification)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(a => a.Severity)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(a => a.Confidence)
            .IsRequired()
            .HasColumnType("double precision");

        builder.Property(a => a.Priority)
            .IsRequired()
            .HasMaxLength(50);

        var listComparer = new ValueComparer<List<string>>(
            (c1, c2) => (c1 == null && c2 == null) || (c1 != null && c2 != null && c1.SequenceEqual(c2)),
            c => c == null ? 0 : c.Aggregate(0, (a, v) => HashCode.Combine(a, v != null ? v.GetHashCode() : 0)),
            c => c == null ? new List<string>() : c.ToList());

        builder.Property(a => a.Hazards)
            .HasConversion(
                v => JsonSerializer.Serialize(v, _jsonOptions),
                v => JsonSerializer.Deserialize<List<string>>(v, _jsonOptions) ?? new List<string>(),
                listComparer
            )
            .HasColumnType("jsonb");

        builder.Property(a => a.FirstAidSteps)
            .HasConversion(
                v => JsonSerializer.Serialize(v, _jsonOptions),
                v => JsonSerializer.Deserialize<List<string>>(v, _jsonOptions) ?? new List<string>(),
                listComparer
            )
            .HasColumnType("jsonb");

        builder.Property(a => a.IncidentSummary)
            .IsRequired()
            .HasMaxLength(4000);

        builder.Property(a => a.DispatcherBrief)
            .IsRequired()
            .HasMaxLength(4000);

        builder.Property(a => a.RecommendedUnits)
            .HasConversion(
                v => JsonSerializer.Serialize(v, _jsonOptions),
                v => JsonSerializer.Deserialize<List<string>>(v, _jsonOptions) ?? new List<string>(),
                listComparer
            )
            .HasColumnType("jsonb");

        builder.Property(a => a.RequiresImmediateEvacuation)
            .IsRequired()
            .HasColumnType("boolean");

        builder.Property(a => a.SuggestedCategory)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(a => a.LikelyCauses)
            .HasConversion(
                v => JsonSerializer.Serialize(v, _jsonOptions),
                v => JsonSerializer.Deserialize<List<string>>(v, _jsonOptions) ?? new List<string>(),
                listComparer
            )
            .HasColumnType("jsonb");

        builder.Property(a => a.EscalationRisks)
            .HasConversion(
                v => JsonSerializer.Serialize(v, _jsonOptions),
                v => JsonSerializer.Deserialize<List<string>>(v, _jsonOptions) ?? new List<string>(),
                listComparer
            )
            .HasColumnType("jsonb");

        builder.Property(a => a.ResponderPrecautions)
            .HasConversion(
                v => JsonSerializer.Serialize(v, _jsonOptions),
                v => JsonSerializer.Deserialize<List<string>>(v, _jsonOptions) ?? new List<string>(),
                listComparer
            )
            .HasColumnType("jsonb");

        builder.Property(a => a.ResponseUrgency)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(a => a.IsAvailable)
            .IsRequired()
            .HasColumnType("boolean");

        builder.Property(a => a.CreatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.Property(a => a.UpdatedAt)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.HasOne(a => a.EmergencyAlert)
            .WithOne(e => e.AlertAnalysis)
            .HasForeignKey<AlertAnalysis>(a => a.EmergencyAlertId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(a => a.EmergencyAlertId)
            .IsUnique();

        builder.ToTable("AlertAnalyses");
    }
}
