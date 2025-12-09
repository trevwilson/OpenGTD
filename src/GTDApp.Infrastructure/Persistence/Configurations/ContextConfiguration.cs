using GTDApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GTDApp.Infrastructure.Persistence.Configurations;

public class ContextConfiguration : IEntityTypeConfiguration<Context>
{
    public void Configure(EntityTypeBuilder<Context> builder)
    {
        builder.ToTable("Contexts");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(c => c.DisplayName)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(c => c.Description)
            .HasMaxLength(500);

        builder.Property(c => c.Icon)
            .HasMaxLength(50);

        // Unique constraint on name
        builder.HasIndex(c => c.Name)
            .IsUnique();

        // Index for active contexts
        builder.HasIndex(c => c.IsActive);

        // Seed default GTD contexts
        // Using a fixed date for seed data to ensure deterministic migrations
        var seedDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        builder.HasData(
            new Context { Id = 1, Name = "computer", DisplayName = "@computer", Icon = "💻", SortOrder = 1, IsActive = true, CreatedAt = seedDate },
            new Context { Id = 2, Name = "phone", DisplayName = "@phone", Icon = "📱", SortOrder = 2, IsActive = true, CreatedAt = seedDate },
            new Context { Id = 3, Name = "errands", DisplayName = "@errands", Icon = "🚗", SortOrder = 3, IsActive = true, CreatedAt = seedDate },
            new Context { Id = 4, Name = "home", DisplayName = "@home", Icon = "🏠", SortOrder = 4, IsActive = true, CreatedAt = seedDate },
            new Context { Id = 5, Name = "office", DisplayName = "@office", Icon = "🏢", SortOrder = 5, IsActive = true, CreatedAt = seedDate },
            new Context { Id = 6, Name = "anywhere", DisplayName = "@anywhere", Icon = "🌍", SortOrder = 6, IsActive = true, CreatedAt = seedDate }
        );
    }
}
