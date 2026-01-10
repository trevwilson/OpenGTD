using System.Text.Json;
using GTDApp.Features.Actions;
using GTDApp.Features.Actions.Dependencies;
using GTDApp.Features.Admin.SeedData;
using GTDApp.Features.Attachments;
using GTDApp.Features.Inbox;
using GTDApp.Features.Projects;
using GTDApp.Features.Reference;
using GTDApp.Features.SomedayMaybe;
using GTDApp.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GTDApp.Features.Admin;

/// <summary>
/// Service for seeding the database with test data.
/// </summary>
public class DatabaseSeeder
{
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        IDbContextFactory<GTDDbContext> contextFactory,
        ILogger<DatabaseSeeder> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    /// <summary>
    /// Clears all data from the database (except seed data like contexts).
    /// </summary>
    public async Task ClearAllDataAsync()
    {
        _logger.LogInformation("Clearing all data from database...");

        await using var context = _contextFactory.CreateDbContext();

        // Delete in order to respect foreign key constraints
        context.ReferenceTags.RemoveRange(context.ReferenceTags);
        context.TaskDependencies.RemoveRange(context.TaskDependencies);
        context.Attachments.RemoveRange(context.Attachments);
        context.ActionItems.RemoveRange(context.ActionItems);
        context.InboxItems.RemoveRange(context.InboxItems);
        context.Projects.RemoveRange(context.Projects);
        context.SomedayMaybeItems.RemoveRange(context.SomedayMaybeItems);
        context.ReferenceItems.RemoveRange(context.ReferenceItems);
        context.Tags.RemoveRange(context.Tags);

        await context.SaveChangesAsync();

        _logger.LogInformation("Database cleared successfully");
    }

    /// <summary>
    /// Seeds the database with minimal test data.
    /// </summary>
    public async Task SeedMinimalAsync()
    {
        _logger.LogInformation("Seeding database with minimal test data...");

        await using var context = _contextFactory.CreateDbContext();

        MinimalSeedData.Seed(context);
        await context.SaveChangesAsync();

        _logger.LogInformation("Minimal seed data added successfully");
    }

    /// <summary>
    /// Seeds the database with comprehensive test data covering various scenarios.
    /// </summary>
    public async Task SeedComprehensiveAsync()
    {
        _logger.LogInformation("Seeding database with comprehensive test data...");

        await using var context = _contextFactory.CreateDbContext();

        ComprehensiveSeedData.Seed(context);
        await context.SaveChangesAsync();

        _logger.LogInformation("Comprehensive seed data added successfully");
    }

    /// <summary>
    /// Seeds the database with UI testing data - maximum visual variety for design iteration.
    /// </summary>
    public async Task SeedUITestingAsync()
    {
        _logger.LogInformation("Seeding database with UI testing data...");

        await using var context = _contextFactory.CreateDbContext();

        UITestingSeedData.Seed(context);
        await context.SaveChangesAsync();

        _logger.LogInformation("UI testing seed data added successfully");
    }

    /// <summary>
    /// Seeds the database with load testing data - high volume for performance testing.
    /// </summary>
    public async Task SeedLoadTestingAsync()
    {
        _logger.LogInformation("Seeding database with load testing data...");

        await using var context = _contextFactory.CreateDbContext();

        LoadTestingSeedData.Seed(context);
        await context.SaveChangesAsync();

        _logger.LogInformation("Load testing seed data added successfully");
    }

    /// <summary>
    /// Resets the database to a clean state and seeds with the specified data set.
    /// </summary>
    public async Task ResetAndSeedAsync(SeedDataOption option)
    {
        _logger.LogInformation("Resetting database and seeding with {Option} data...", option);

        await ClearAllDataAsync();

        switch (option)
        {
            case SeedDataOption.Minimal:
                await SeedMinimalAsync();
                break;
            case SeedDataOption.Comprehensive:
                await SeedComprehensiveAsync();
                break;
            case SeedDataOption.UITesting:
                await SeedUITestingAsync();
                break;
            case SeedDataOption.LoadTesting:
                await SeedLoadTestingAsync();
                break;
            case SeedDataOption.None:
                _logger.LogInformation("Database reset to empty state (no seed data)");
                break;
            default:
                throw new ArgumentException($"Unknown seed data option: {option}", nameof(option));
        }

        _logger.LogInformation("Database reset and seeding completed");
    }

    /// <summary>
    /// Gets statistics about the current database state.
    /// </summary>
    public async Task<DatabaseStats> GetStatsAsync()
    {
        await using var context = _contextFactory.CreateDbContext();

        return new DatabaseStats
        {
            InboxItems = await context.InboxItems.CountAsync(),
            UnprocessedInboxItems = await context.InboxItems.CountAsync(), // All inbox items are unprocessed
            Projects = await context.Projects.CountAsync(),
            ActiveProjects = await context.Projects.CountAsync(p => p.Status == ProjectStatus.Active),
            ActionItems = await context.ActionItems.CountAsync(),
            ActiveActions = await context.ActionItems.CountAsync(a => a.Status == ActionItemStatus.Active),
            NextActions = await context.ActionItems.CountAsync(a => a.IsNextAction && a.Status == ActionItemStatus.Active),
            SomedayMaybeItems = await context.SomedayMaybeItems.CountAsync(),
            ReferenceItems = await context.ReferenceItems.CountAsync(),
            Tags = await context.Tags.CountAsync(),
            TaskDependencies = await context.TaskDependencies.CountAsync()
        };
    }

    /// <summary>
    /// Exports the entire database state to JSON (excluding contexts which are seed data).
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1869:Cache and reuse 'JsonSerializerOptions' instances", Justification = "Not a hot path - never called repeatedly")]
    public async Task<string> ExportDatabaseAsync()
    {
        _logger.LogInformation("Exporting database state to JSON...");

        await using var context = _contextFactory.CreateDbContext();

        var exportData = new DatabaseExport
        {
            ExportedAt = DateTime.UtcNow,
            Tags = await context.Tags.ToListAsync(),
            InboxItems = await context.InboxItems.ToListAsync(),
            Projects = await context.Projects.ToListAsync(),
            ActionItems = await context.ActionItems
                .Include(a => a.Prerequisites)
                .ToListAsync(),
            SomedayMaybeItems = await context.SomedayMaybeItems.ToListAsync(),
            ReferenceItems = await context.ReferenceItems.ToListAsync(),
            ReferenceTags = await context.ReferenceTags.ToListAsync(),
            TaskDependencies = await context.TaskDependencies.ToListAsync(),
            Attachments = await context.Attachments.ToListAsync()
        };

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        var json = JsonSerializer.Serialize(exportData, options);
        _logger.LogInformation("Database exported successfully");

        return json;
    }

    /// <summary>
    /// Imports database state from JSON, clearing existing data first.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1869:Cache and reuse 'JsonSerializerOptions' instances", Justification = "Not a hot path - never called repeatedly")]
    public async Task ImportDatabaseAsync(string jsonData)
    {
        _logger.LogInformation("Importing database state from JSON...");

        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        var exportData = JsonSerializer.Deserialize<DatabaseExport>(jsonData, options)
            ?? throw new InvalidOperationException("Invalid JSON data");

        // Clear existing data
        await ClearAllDataAsync();

        await using var context = _contextFactory.CreateDbContext();

        // Import in order to respect foreign key constraints
        // 1. Tags (no dependencies)
        if (exportData.Tags?.Count > 0)
        {
            context.Tags.AddRange(exportData.Tags);
            await context.SaveChangesAsync();
        }

        // 2. InboxItems (no dependencies)
        if (exportData.InboxItems?.Count > 0)
        {
            context.InboxItems.AddRange(exportData.InboxItems);
            await context.SaveChangesAsync();
        }

        // 3. Projects (no dependencies)
        if (exportData.Projects?.Count > 0)
        {
            context.Projects.AddRange(exportData.Projects);
            await context.SaveChangesAsync();
        }

        // 4. ActionItems (may reference Projects)
        if (exportData.ActionItems?.Count > 0)
        {
            // Clear navigation properties to avoid issues with EF tracking
            foreach (var action in exportData.ActionItems)
            {
                action.Prerequisites = new List<TaskDependency>();
                action.Dependents = new List<TaskDependency>();
            }
            context.ActionItems.AddRange(exportData.ActionItems);
            await context.SaveChangesAsync();
        }

        // 5. SomedayMaybeItems (may reference InboxItems)
        if (exportData.SomedayMaybeItems?.Count > 0)
        {
            context.SomedayMaybeItems.AddRange(exportData.SomedayMaybeItems);
            await context.SaveChangesAsync();
        }

        // 6. ReferenceItems (no dependencies)
        if (exportData.ReferenceItems?.Count > 0)
        {
            context.ReferenceItems.AddRange(exportData.ReferenceItems);
            await context.SaveChangesAsync();
        }

        // 7. ReferenceTags (references Tags and ReferenceItems)
        if (exportData.ReferenceTags?.Count > 0)
        {
            context.ReferenceTags.AddRange(exportData.ReferenceTags);
            await context.SaveChangesAsync();
        }

        // 8. TaskDependencies (references ActionItems)
        if (exportData.TaskDependencies?.Count > 0)
        {
            context.TaskDependencies.AddRange(exportData.TaskDependencies);
            await context.SaveChangesAsync();
        }

        // 9. Attachments (references various entities)
        if (exportData.Attachments?.Count > 0)
        {
            context.Attachments.AddRange(exportData.Attachments);
            await context.SaveChangesAsync();
        }

        _logger.LogInformation("Database imported successfully");
    }
}

/// <summary>
/// Data structure for database export/import.
/// </summary>
public class DatabaseExport
{
    public DateTime ExportedAt { get; set; }
    public List<Tag>? Tags { get; set; }
    public List<InboxItem>? InboxItems { get; set; }
    public List<Project>? Projects { get; set; }
    public List<ActionItem>? ActionItems { get; set; }
    public List<SomedayMaybeItem>? SomedayMaybeItems { get; set; }
    public List<ReferenceItem>? ReferenceItems { get; set; }
    public List<ReferenceTag>? ReferenceTags { get; set; }
    public List<TaskDependency>? TaskDependencies { get; set; }
    public List<Attachment>? Attachments { get; set; }
}

/// <summary>
/// Options for seed data sets.
/// </summary>
public enum SeedDataOption
{
    /// <summary>
    /// No seed data - empty database (except default contexts).
    /// </summary>
    None = 0,

    /// <summary>
    /// Minimal seed data - just enough to test basic functionality.
    /// </summary>
    Minimal = 1,

    /// <summary>
    /// Comprehensive seed data - covers wide variety of scenarios.
    /// </summary>
    Comprehensive = 2,

    /// <summary>
    /// UI testing seed data - maximum visual variety for design iteration.
    /// Many tasks with different priorities, contexts, deadlines, energy levels.
    /// Large inbox for testing inbox UI.
    /// </summary>
    UITesting = 3,

    /// <summary>
    /// Load testing seed data - high volume for performance testing.
    /// 500 inbox, 50 projects, 1000 actions, 200 someday/maybe, 200 reference.
    /// </summary>
    LoadTesting = 4
}

/// <summary>
/// Statistics about the current database state.
/// </summary>
public class DatabaseStats
{
    public int InboxItems { get; set; }
    public int UnprocessedInboxItems { get; set; }
    public int Projects { get; set; }
    public int ActiveProjects { get; set; }
    public int ActionItems { get; set; }
    public int ActiveActions { get; set; }
    public int NextActions { get; set; }
    public int SomedayMaybeItems { get; set; }
    public int ReferenceItems { get; set; }
    public int Tags { get; set; }
    public int TaskDependencies { get; set; }
}
