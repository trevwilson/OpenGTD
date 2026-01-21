using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace OpenGTD.Features.Recurrence;

public class RecurrencePatternConfiguration : IEntityTypeConfiguration<RecurrencePattern>
{
    public void Configure(EntityTypeBuilder<RecurrencePattern> builder)
    {
        builder.ToTable("RecurrencePatterns");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(r => r.TemplateTitle)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(r => r.TemplateDescription)
            .HasMaxLength(4000);

        // Enum conversions
        builder.Property(r => r.Type)
            .HasConversion<int>();

        builder.Property(r => r.Frequency)
            .HasConversion<int?>();

        builder.Property(r => r.DaysOfWeek)
            .HasConversion<int?>();

        builder.Property(r => r.IntervalUnit)
            .HasConversion<int?>();

        builder.Property(r => r.TemplatePriority)
            .HasConversion<int>();

        builder.Property(r => r.TemplateEnergyLevel)
            .HasConversion<int?>();

        #region Relationships

        builder.HasOne(r => r.TemplateContext)
            .WithMany()
            .HasForeignKey(r => r.TemplateContextId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(r => r.TemplateProject)
            .WithMany()
            .HasForeignKey(r => r.TemplateProjectId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(r => r.CurrentActionItem)
            .WithMany()
            .HasForeignKey(r => r.CurrentActionItemId)
            .OnDelete(DeleteBehavior.SetNull);

        #endregion

        #region Indexes

        builder.HasIndex(r => r.IsActive);
        builder.HasIndex(r => r.Type);
        builder.HasIndex(r => r.CurrentActionItemId);

        #endregion
    }
}
