using OpenGTD.Features.Actions;
using OpenGTD.Features.Actions.Dependencies;
using OpenGTD.Features.Attachments;
using OpenGTD.Features.Contexts;
using OpenGTD.Features.Inbox;
using OpenGTD.Features.Projects;
using OpenGTD.Features.Recurrence;
using OpenGTD.Features.Reference;
using OpenGTD.Features.SomedayMaybe;
using OpenGTD.Features.WeeklyReview;
using Microsoft.EntityFrameworkCore;

namespace OpenGTD.Shared.Persistence;

/// <summary>
/// Entity Framework Core database context for the GTD application.
/// </summary>
public sealed class GTDDbContext : DbContext
{
    public GTDDbContext(DbContextOptions<GTDDbContext> options) : base(options)
    {
    }

    // Core GTD entities
    public DbSet<InboxItem> InboxItems => Set<InboxItem>();
    public DbSet<ActionItem> ActionItems => Set<ActionItem>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Context> Contexts => Set<Context>();

    // Supporting entities
    public DbSet<TaskDependency> TaskDependencies => Set<TaskDependency>();
    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<RecurrencePattern> RecurrencePatterns => Set<RecurrencePattern>();

    // Non-actionable outcomes
    public DbSet<SomedayMaybeItem> SomedayMaybeItems => Set<SomedayMaybeItem>();
    public DbSet<ReferenceItem> ReferenceItems => Set<ReferenceItem>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<ReferenceTag> ReferenceTags => Set<ReferenceTag>();

    // Review tracking
    public DbSet<ReviewLog> ReviewLogs => Set<ReviewLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply all entity configurations from this assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GTDDbContext).Assembly);
    }

    public override int SaveChanges()
    {
        UpdateAuditFields();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        UpdateAuditFields();
        return base.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Automatically set CreatedAt and ModifiedAt timestamps.
    /// </summary>
    private void UpdateAuditFields()
    {
        var now = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    if (entry.Entity.CreatedAt == default)
                        entry.Entity.CreatedAt = now;
                    break;
                case EntityState.Modified:
                    entry.Entity.ModifiedAt = now;
                    break;
            }
        }
    }
}
