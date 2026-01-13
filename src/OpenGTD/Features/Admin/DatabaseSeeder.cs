using System.Text.Json;
using OpenGTD.Features.Actions;
using OpenGTD.Features.Actions.Dependencies;
using OpenGTD.Features.Admin.SeedData;
using OpenGTD.Features.Attachments;
using OpenGTD.Features.Inbox;
using OpenGTD.Features.Projects;
using OpenGTD.Features.Reference;
using OpenGTD.Features.SomedayMaybe;
using OpenGTD.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace OpenGTD.Features.Admin;

/// <summary>
/// Service for seeding the database with test data.
/// </summary>
public class DatabaseSeeder
{
    private readonly GTDDbContext _context;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        GTDDbContext context,
        ILogger<DatabaseSeeder> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Clears all data from the database (except seed data like contexts).
    /// </summary>
    public async Task ClearAllDataAsync()
    {
        _logger.LogInformation("Clearing all data from database...");

        

        // Delete in order to respect foreign key constraints
        _context.ReferenceTags.RemoveRange(_context.ReferenceTags);
        _context.TaskDependencies.RemoveRange(_context.TaskDependencies);
        _context.Attachments.RemoveRange(_context.Attachments);
        _context.ActionItems.RemoveRange(_context.ActionItems);
        _context.InboxItems.RemoveRange(_context.InboxItems);
        _context.Projects.RemoveRange(_context.Projects);
        _context.SomedayMaybeItems.RemoveRange(_context.SomedayMaybeItems);
        _context.ReferenceItems.RemoveRange(_context.ReferenceItems);
        _context.Tags.RemoveRange(_context.Tags);

        await _context.SaveChangesAsync();

        _logger.LogInformation("Database cleared successfully");
    }

    /// <summary>
    /// Seeds the database with minimal test data.
    /// </summary>
    public async Task SeedMinimalAsync()
    {
        _logger.LogInformation("Seeding database with minimal test data...");

        

        MinimalSeedData.Seed(_context);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Minimal seed data added successfully");
    }

    /// <summary>
    /// Seeds the database with comprehensive test data covering various scenarios.
    /// </summary>
    public async Task SeedComprehensiveAsync()
    {
        _logger.LogInformation("Seeding database with comprehensive test data...");

        

        ComprehensiveSeedData.Seed(_context);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Comprehensive seed data added successfully");
    }

    /// <summary>
    /// Seeds the database with UI testing data - maximum visual variety for design iteration.
    /// </summary>
    public async Task SeedUITestingAsync()
    {
        _logger.LogInformation("Seeding database with UI testing data...");

        

        UITestingSeedData.Seed(_context);
        await _context.SaveChangesAsync();

        _logger.LogInformation("UI testing seed data added successfully");
    }

    /// <summary>
    /// Seeds the database with load testing data - high volume for performance testing.
    /// </summary>
    public async Task SeedLoadTestingAsync()
    {
        _logger.LogInformation("Seeding database with load testing data...");

        

        LoadTestingSeedData.Seed(_context);
        await _context.SaveChangesAsync();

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
        

        return new DatabaseStats
        {
            InboxItems = await _context.InboxItems.CountAsync(),
            UnprocessedInboxItems = await _context.InboxItems.CountAsync(), // All inbox items are unprocessed
            Projects = await _context.Projects.CountAsync(),
            ActiveProjects = await _context.Projects.CountAsync(p => p.Status == ProjectStatus.Active),
            ActionItems = await _context.ActionItems.CountAsync(),
            ActiveActions = await _context.ActionItems.CountAsync(a => a.Status == ActionItemStatus.Active),
            NextActions = await _context.ActionItems.CountAsync(a => a.IsNextAction && a.Status == ActionItemStatus.Active),
            SomedayMaybeItems = await _context.SomedayMaybeItems.CountAsync(),
            ReferenceItems = await _context.ReferenceItems.CountAsync(),
            Tags = await _context.Tags.CountAsync(),
            TaskDependencies = await _context.TaskDependencies.CountAsync()
        };
    }

    /// <summary>
    /// Exports the entire database state to JSON (excluding contexts which are seed data).
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1869:Cache and reuse 'JsonSerializerOptions' instances", Justification = "Not a hot path - never called repeatedly")]
    public async Task<string> ExportDatabaseAsync()
    {
        _logger.LogInformation("Exporting database state to JSON...");

        

        var exportData = new DatabaseExport
        {
            ExportedAt = DateTime.UtcNow,
            Tags = await _context.Tags.ToListAsync(),
            InboxItems = await _context.InboxItems.ToListAsync(),
            Projects = await _context.Projects.ToListAsync(),
            ActionItems = await _context.ActionItems
                .Include(a => a.Prerequisites)
                .ToListAsync(),
            SomedayMaybeItems = await _context.SomedayMaybeItems.ToListAsync(),
            ReferenceItems = await _context.ReferenceItems.ToListAsync(),
            ReferenceTags = await _context.ReferenceTags.ToListAsync(),
            TaskDependencies = await _context.TaskDependencies.ToListAsync(),
            Attachments = await _context.Attachments.ToListAsync()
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

        

        // Import in order to respect foreign key constraints
        // 1. Tags (no dependencies)
        if (exportData.Tags?.Count > 0)
        {
            _context.Tags.AddRange(exportData.Tags);
            await _context.SaveChangesAsync();
        }

        // 2. InboxItems (no dependencies)
        if (exportData.InboxItems?.Count > 0)
        {
            _context.InboxItems.AddRange(exportData.InboxItems);
            await _context.SaveChangesAsync();
        }

        // 3. Projects (no dependencies)
        if (exportData.Projects?.Count > 0)
        {
            _context.Projects.AddRange(exportData.Projects);
            await _context.SaveChangesAsync();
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
            _context.ActionItems.AddRange(exportData.ActionItems);
            await _context.SaveChangesAsync();
        }

        // 5. SomedayMaybeItems (may reference InboxItems)
        if (exportData.SomedayMaybeItems?.Count > 0)
        {
            _context.SomedayMaybeItems.AddRange(exportData.SomedayMaybeItems);
            await _context.SaveChangesAsync();
        }

        // 6. ReferenceItems (no dependencies)
        if (exportData.ReferenceItems?.Count > 0)
        {
            _context.ReferenceItems.AddRange(exportData.ReferenceItems);
            await _context.SaveChangesAsync();
        }

        // 7. ReferenceTags (references Tags and ReferenceItems)
        if (exportData.ReferenceTags?.Count > 0)
        {
            _context.ReferenceTags.AddRange(exportData.ReferenceTags);
            await _context.SaveChangesAsync();
        }

        // 8. TaskDependencies (references ActionItems)
        if (exportData.TaskDependencies?.Count > 0)
        {
            _context.TaskDependencies.AddRange(exportData.TaskDependencies);
            await _context.SaveChangesAsync();
        }

        // 9. Attachments (references various entities)
        if (exportData.Attachments?.Count > 0)
        {
            _context.Attachments.AddRange(exportData.Attachments);
            await _context.SaveChangesAsync();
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
