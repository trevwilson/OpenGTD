using GTDApp.Features.Actions;
using GTDApp.Features.Inbox;
using GTDApp.Features.Projects;
using GTDApp.Shared;
using GTDApp.Shared.Persistence;

namespace GTDApp.Features.Admin.SeedData;

/// <summary>
/// Minimal seed data for basic testing - just enough to verify core functionality.
/// </summary>
public static class MinimalSeedData
{
    public static void Seed(GTDDbContext context)
    {
        var now = DateTime.UtcNow;
        var baseDate = new DateTime(now.Year, now.Month, now.Day, 0, 0, 0, DateTimeKind.Utc);

        // Add a few unprocessed inbox items
        var inboxItems = new List<InboxItem>
        {
            new InboxItem
            {
                Id = 1001,
                Title = "Review quarterly budget",
                Description = "Need to check the Q1 budget numbers",
                Type = InboxItemType.Note,
                CapturedAt = baseDate.AddHours(-2),
                IsProcessed = false
            },
            new InboxItem
            {
                Id = 1002,
                Title = "Call dentist to schedule cleaning",
                Type = InboxItemType.Note,
                CapturedAt = baseDate.AddHours(-1),
                IsProcessed = false
            },
            new InboxItem
            {
                Id = 1003,
                Title = "Research vacation destinations",
                Description = "Looking for ideas for summer trip",
                Type = InboxItemType.Note,
                CapturedAt = baseDate,
                IsProcessed = false
            }
        };

        context.InboxItems.AddRange(inboxItems);

        // Add one simple project with a couple actions
        var project = new Project
        {
            Id = 2001,
            Title = "Organize Home Office",
            Description = "Clean up and organize the home office space",
            Status = ProjectStatus.Active,
            Priority = Priority.Normal,
            CreatedAt = baseDate.AddDays(-5)
        };

        context.Projects.Add(project);

        var actions = new List<ActionItem>
        {
            new ActionItem
            {
                Id = 3001,
                Title = "Sort through desk drawers",
                Description = "Remove old papers and organize supplies",
                Status = ActionItemStatus.Active,
                Priority = Priority.Normal,
                ProjectId = 2001,
                ContextId = 4, // @home
                EnergyLevel = EnergyLevel.Low,
                EstimatedMinutes = 30,
                IsNextAction = true,
                CreatedAt = baseDate.AddDays(-4)
            },
            new ActionItem
            {
                Id = 3002,
                Title = "Buy desk organizer",
                Description = "Get a new organizer for pens and supplies",
                Status = ActionItemStatus.Active,
                Priority = Priority.Normal,
                ProjectId = 2001,
                ContextId = 3, // @errands
                EnergyLevel = EnergyLevel.Low,
                EstimatedMinutes = 15,
                IsNextAction = false,
                CreatedAt = baseDate.AddDays(-3)
            }
        };

        context.ActionItems.AddRange(actions);
    }
}
