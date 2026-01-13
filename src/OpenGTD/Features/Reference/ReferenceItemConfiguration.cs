using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace OpenGTD.Features.Reference;

public class ReferenceItemConfiguration : IEntityTypeConfiguration<ReferenceItem>
{
    public void Configure(EntityTypeBuilder<ReferenceItem> builder)
    {
        builder.ToTable("ReferenceItems");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(r => r.Title)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(r => r.Description)
            .HasMaxLength(4000);

        builder.Property(r => r.FilePath)
            .HasMaxLength(2000);

        // Configure Source as a complex type
        builder.ComplexProperty(r => r.Source, source =>
        {
            source.Property(s => s.SourcePath).HasMaxLength(2000);
            source.Property(s => s.ExternalId).HasMaxLength(500);
            source.Property(s => s.ExternalSource).HasMaxLength(500);
        });
    }
}
