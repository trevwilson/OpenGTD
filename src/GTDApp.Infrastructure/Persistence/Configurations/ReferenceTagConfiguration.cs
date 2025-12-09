using GTDApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GTDApp.Infrastructure.Persistence.Configurations;

public class ReferenceTagConfiguration : IEntityTypeConfiguration<ReferenceTag>
{
    public void Configure(EntityTypeBuilder<ReferenceTag> builder)
    {
        builder.ToTable("ReferenceTags");

        // Composite primary key
        builder.HasKey(rt => new { rt.ReferenceItemId, rt.TagId });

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
