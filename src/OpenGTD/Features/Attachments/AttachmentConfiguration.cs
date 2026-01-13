using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace OpenGTD.Features.Attachments;

public class AttachmentConfiguration : IEntityTypeConfiguration<Attachment>
{
    public void Configure(EntityTypeBuilder<Attachment> builder)
    {
        builder.ToTable("Attachments");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(a => a.FileName)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(a => a.FilePath)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(a => a.MimeType)
            .HasMaxLength(100);

        builder.Property(a => a.Notes)
            .HasMaxLength(1000);

        builder.Property(a => a.ExternalId)
            .HasMaxLength(500);

        builder.Property(a => a.Type)
            .HasConversion<int>();

        // Polymorphic relationships (an attachment belongs to one of these)
        builder.HasOne(a => a.ActionItem)
            .WithMany(ai => ai.Attachments)
            .HasForeignKey(a => a.ActionItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.Project)
            .WithMany(p => p.Attachments)
            .HasForeignKey(a => a.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.InboxItem)
            .WithMany(i => i.Attachments)
            .HasForeignKey(a => a.InboxItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.ReferenceItem)
            .WithMany(r => r.Attachments)
            .HasForeignKey(a => a.ReferenceItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.SomedayMaybeItem)
            .WithMany(s => s.Attachments)
            .HasForeignKey(a => a.SomedayMaybeItemId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes for finding attachments by parent
        builder.HasIndex(a => a.ActionItemId);
        builder.HasIndex(a => a.ProjectId);
        builder.HasIndex(a => a.InboxItemId);
        builder.HasIndex(a => a.ReferenceItemId);
        builder.HasIndex(a => a.SomedayMaybeItemId);
    }
}
