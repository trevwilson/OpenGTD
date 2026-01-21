using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpenGTD.Features.Recurrence;

namespace OpenGTD.Features.Actions;

public class ActionItemConfiguration : IEntityTypeConfiguration<ActionItem>
{
    public void Configure(EntityTypeBuilder<ActionItem> builder)
    {
        builder.ToTable("ActionItems");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(a => a.Title)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(a => a.Description)
            .HasMaxLength(4000);

        builder.Property(a => a.WaitingFor)
            .HasMaxLength(500);

        // MIGRATION NOTE: SQLite stores enums as integers.
        // For SQL Server, consider using .HasConversion<string>() for readability.
        builder.Property(a => a.Status)
            .HasConversion<int>();

        builder.Property(a => a.Priority)
            .HasConversion<int>();

        builder.Property(a => a.EnergyLevel)
            .HasConversion<int?>();

        #region Relationships

        builder.HasOne(a => a.Context)
            .WithMany(c => c.ActionItems)
            .HasForeignKey(a => a.ContextId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(a => a.Project)
            .WithMany(p => p.ActionItems)
            .HasForeignKey(a => a.ProjectId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(a => a.RecurrencePattern)
            .WithMany()
            .HasForeignKey(a => a.RecurrencePatternId)
            .OnDelete(DeleteBehavior.SetNull);

        // Configure Source as a complex type
        builder.ComplexProperty(a => a.Source, source =>
        {
            source.Property(s => s.SourcePath).HasMaxLength(2000);
            source.Property(s => s.ExternalId).HasMaxLength(500);
            source.Property(s => s.ExternalSource).HasMaxLength(500);
        });

        #endregion

        #region Indexes

        // Single-column indexes for common filters
        builder.HasIndex(a => a.Status);
        builder.HasIndex(a => a.ContextId);
        builder.HasIndex(a => a.ProjectId);
        builder.HasIndex(a => a.IsNextAction);
        builder.HasIndex(a => a.Priority);

        // MIGRATION NOTE: SQLite optimizes this composite index for "Next Actions" queries.
        // SQL Server may benefit from different index strategies depending on query patterns.
        builder.HasIndex(a => new { a.Status, a.IsNextAction });
        builder.HasIndex(a => new { a.Status, a.ContextId });
        builder.HasIndex(a => new { a.Status, a.ContextId, a.IsNextAction });

        // Index for start date filtering (tasks that become available)
        builder.HasIndex(a => a.StartDate);

        // Index for recurrence pattern lookups
        builder.HasIndex(a => a.RecurrencePatternId);

        #endregion
    }
}
