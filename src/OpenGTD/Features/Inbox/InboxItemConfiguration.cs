using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace OpenGTD.Features.Inbox;

public class InboxItemConfiguration : IEntityTypeConfiguration<InboxItem>
{
    public void Configure(EntityTypeBuilder<InboxItem> builder)
    {
        builder.ToTable("InboxItems");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Id)
            .HasDefaultValueSql("gen_random_uuid()");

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

        // Index for inbox ordering
        builder.HasIndex(i => i.CapturedAt);

        // Parsed suggestions
        builder.Property(i => i.RawTitle)
            .HasMaxLength(500);

        builder.Property(i => i.PendingProjectName)
            .HasMaxLength(200);

        builder.Property(i => i.SuggestedPriority)
            .HasConversion<int?>();

        builder.Property(i => i.SuggestedDestination)
            .HasConversion<int?>();

        // Foreign keys for suggested context/project (optional, no cascade delete)
        builder.HasOne(i => i.SuggestedContext)
            .WithMany()
            .HasForeignKey(i => i.SuggestedContextId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(i => i.SuggestedProject)
            .WithMany()
            .HasForeignKey(i => i.SuggestedProjectId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
