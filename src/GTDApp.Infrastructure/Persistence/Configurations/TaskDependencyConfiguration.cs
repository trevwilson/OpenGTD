using GTDApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GTDApp.Infrastructure.Persistence.Configurations;

public class TaskDependencyConfiguration : IEntityTypeConfiguration<TaskDependency>
{
    public void Configure(EntityTypeBuilder<TaskDependency> builder)
    {
        builder.ToTable("TaskDependencies");

        // Composite primary key
        builder.HasKey(td => new { td.DependentTaskId, td.PrerequisiteTaskId });

        // Self-referencing many-to-many relationship
        builder.HasOne(td => td.DependentTask)
            .WithMany(a => a.Prerequisites)
            .HasForeignKey(td => td.DependentTaskId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(td => td.PrerequisiteTask)
            .WithMany(a => a.Dependents)
            .HasForeignKey(td => td.PrerequisiteTaskId)
            .OnDelete(DeleteBehavior.Cascade);

        // Index for finding all prerequisites of a task
        builder.HasIndex(td => td.DependentTaskId);

        // Index for finding all tasks that depend on a given task
        builder.HasIndex(td => td.PrerequisiteTaskId);

        // MIGRATION NOTE: SQLite doesn't support check constraints in the same way as SQL Server.
        // The application layer should validate that DependentTaskId != PrerequisiteTaskId.
        // For SQL Server, you could add:
        // builder.HasCheckConstraint("CK_TaskDependency_NoSelfRef", "[DependentTaskId] <> [PrerequisiteTaskId]");
    }
}
