using OpenGTD.Features.Actions;
using OpenGTD.Features.Inbox;
using OpenGTD.Features.Projects;
using OpenGTD.Shared;
using OpenGTD.Shared.Persistence;

namespace OpenGTD.Features.Admin.SeedData;

/// <summary>
/// Minimal seed data for basic testing - just enough to verify core functionality.
/// </summary>
public static class MinimalSeedData
{
    // Context GUIDs (from ContextConfiguration)
    private static readonly Guid ContextErrands = Guid.Parse("10000000-0000-0000-0000-000000000003");
    private static readonly Guid ContextHome = Guid.Parse("10000000-0000-0000-0000-000000000004");

    // Inbox Item GUIDs (30000000-0000-0000-0001-XXXXXXXXXXXX)
    private static readonly Guid Inbox001 = Guid.Parse("30000000-0000-0000-0001-000000000001");
    private static readonly Guid Inbox002 = Guid.Parse("30000000-0000-0000-0001-000000000002");
    private static readonly Guid Inbox003 = Guid.Parse("30000000-0000-0000-0001-000000000003");

    // Project GUIDs (30000000-0000-0000-0002-XXXXXXXXXXXX)
    private static readonly Guid Project001 = Guid.Parse("30000000-0000-0000-0002-000000000001");

    // Action Item GUIDs (30000000-0000-0000-0003-XXXXXXXXXXXX)
    private static readonly Guid Action001 = Guid.Parse("30000000-0000-0000-0003-000000000001");
    private static readonly Guid Action002 = Guid.Parse("30000000-0000-0000-0003-000000000002");

    public static void Seed(GTDDbContext context)
    {
        var now = DateTime.UtcNow;
        var baseDate = new DateTime(now.Year, now.Month, now.Day, 0, 0, 0, DateTimeKind.Utc);

        // Add a few unprocessed inbox items
        var inboxItems = new List<InboxItem>
        {
            new InboxItem
            {
                Id = Inbox001,
                Title = "Review quarterly budget",
                Description = "Need to check the Q1 budget numbers",
                Type = InboxItemType.Note,
                CapturedAt = baseDate.AddHours(-2)
            },
            new InboxItem
            {
                Id = Inbox002,
                Title = "Call dentist to schedule cleaning",
                Type = InboxItemType.Note,
                CapturedAt = baseDate.AddHours(-1)
            },
            new InboxItem
            {
                Id = Inbox003,
                Title = "Research vacation destinations",
                Description = "Looking for ideas for summer trip",
                Type = InboxItemType.Note,
                CapturedAt = baseDate
            }
        };

        context.InboxItems.AddRange(inboxItems);

        // Add one simple project with a couple actions
        var project = new Project
        {
            Id = Project001,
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
                Id = Action001,
                Title = "Sort through desk drawers",
                Description = "Remove old papers and organize supplies",
                Status = ActionItemStatus.Active,
                Priority = Priority.Normal,
                ProjectId = Project001,
                ContextId = ContextHome,
                EnergyLevel = EnergyLevel.Low,
                EstimatedMinutes = 30,
                IsNextAction = true,
                CreatedAt = baseDate.AddDays(-4)
            },
            new ActionItem
            {
                Id = Action002,
                Title = "Buy desk organizer",
                Description = "Get a new organizer for pens and supplies",
                Status = ActionItemStatus.Active,
                Priority = Priority.Normal,
                ProjectId = Project001,
                ContextId = ContextErrands,
                EnergyLevel = EnergyLevel.Low,
                EstimatedMinutes = 15,
                IsNextAction = false,
                CreatedAt = baseDate.AddDays(-3)
            }
        };

        context.ActionItems.AddRange(actions);
    }
}
