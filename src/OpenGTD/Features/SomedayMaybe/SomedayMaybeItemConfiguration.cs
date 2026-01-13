using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace OpenGTD.Features.SomedayMaybe;

public class SomedayMaybeItemConfiguration : IEntityTypeConfiguration<SomedayMaybeItem>
{
    public void Configure(EntityTypeBuilder<SomedayMaybeItem> builder)
    {
        builder.ToTable("SomedayMaybeItems");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(s => s.Title)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(s => s.Description)
            .HasMaxLength(4000);

        builder.Property(s => s.Category)
            .HasMaxLength(100);

        // Configure Source as a complex type
        builder.ComplexProperty(s => s.Source, source =>
        {
            source.Property(s => s.SourcePath).HasMaxLength(2000);
            source.Property(s => s.ExternalId).HasMaxLength(500);
            source.Property(s => s.ExternalSource).HasMaxLength(500);
        });

        // Index for items due for review
        builder.HasIndex(s => s.ReviewDate);

        // Index for category-based browsing
        builder.HasIndex(s => s.Category);
    }
}
