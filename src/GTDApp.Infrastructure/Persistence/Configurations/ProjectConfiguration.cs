using GTDApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GTDApp.Infrastructure.Persistence.Configurations;

public class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("Projects");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Title)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(p => p.Description)
            .HasMaxLength(4000);

        builder.Property(p => p.DesiredOutcome)
            .HasMaxLength(2000);

        // MIGRATION NOTE: SQLite stores enums as integers.
        // For SQL Server, consider using .HasConversion<string>() for readability.
        builder.Property(p => p.Status)
            .HasConversion<int>();

        builder.Property(p => p.Priority)
            .HasConversion<int>();

        // Indexes for common queries
        builder.HasIndex(p => p.Status);
        builder.HasIndex(p => p.Priority);

        // Composite index for filtered project views
        builder.HasIndex(p => new { p.Status, p.Priority });
    }
}
