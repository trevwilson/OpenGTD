using GTDApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GTDApp.Infrastructure.Persistence.Configurations;

public class SomedayMaybeItemConfiguration : IEntityTypeConfiguration<SomedayMaybeItem>
{
    public void Configure(EntityTypeBuilder<SomedayMaybeItem> builder)
    {
        builder.ToTable("SomedayMaybeItems");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Title)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(s => s.Description)
            .HasMaxLength(4000);

        builder.Property(s => s.Category)
            .HasMaxLength(100);

        // Index for items due for review
        builder.HasIndex(s => s.ReviewDate);

        // Index for category-based browsing
        builder.HasIndex(s => s.Category);
    }
}
