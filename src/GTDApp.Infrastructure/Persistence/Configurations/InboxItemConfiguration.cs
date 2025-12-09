using GTDApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GTDApp.Infrastructure.Persistence.Configurations;

public class InboxItemConfiguration : IEntityTypeConfiguration<InboxItem>
{
    public void Configure(EntityTypeBuilder<InboxItem> builder)
    {
        builder.ToTable("InboxItems");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Title)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(i => i.Description)
            .HasMaxLength(4000);

        builder.Property(i => i.SourcePath)
            .HasMaxLength(2000);

        builder.Property(i => i.ExternalId)
            .HasMaxLength(500);

        builder.Property(i => i.ExternalSource)
            .HasMaxLength(500);

        // MIGRATION NOTE: SQLite stores enums as integers.
        builder.Property(i => i.Type)
            .HasConversion<int>();

        builder.Property(i => i.ProcessingOutcome)
            .HasConversion<int?>();

        // Index for unprocessed items (the main inbox query)
        builder.HasIndex(i => i.IsProcessed);

        // Composite index for processing workflow
        builder.HasIndex(i => new { i.IsProcessed, i.CapturedAt });
    }
}
