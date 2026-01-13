using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace OpenGTD.Features.Reference;

public class ReferenceTagConfiguration : IEntityTypeConfiguration<ReferenceTag>
{
    public void Configure(EntityTypeBuilder<ReferenceTag> builder)
    {
        builder.ToTable("ReferenceTags");

        // Primary key on Id (required for PowerSync)
        builder.HasKey(rt => rt.Id);

        // Database-generated UUID for new rows
        builder.Property(rt => rt.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        // Unique constraint on the composite (preserves business rule)
        builder.HasIndex(rt => new { rt.ReferenceItemId, rt.TagId }).IsUnique();

        builder.HasOne(rt => rt.ReferenceItem)
            .WithMany(r => r.ReferenceTags)
            .HasForeignKey(rt => rt.ReferenceItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(rt => rt.Tag)
            .WithMany(t => t.ReferenceTags)
            .HasForeignKey(rt => rt.TagId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
