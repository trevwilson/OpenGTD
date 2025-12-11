using GTDApp.Features.Actions;
using GTDApp.Features.Actions.Dependencies;
using GTDApp.Features.Inbox;
using GTDApp.Features.Processing;
using GTDApp.Features.Projects;
using GTDApp.Features.Reference;
using GTDApp.Features.SomedayMaybe;
using GTDApp.Shared;
using GTDApp.Shared.Persistence;

namespace GTDApp.Features.Admin.SeedData;

/// <summary>
/// Comprehensive seed data covering a wide variety of scenarios:
/// - Multiple projects with different statuses
/// - Action items with dependencies
/// - Various contexts, priorities, energy levels
/// - Inbox items (processed and unprocessed)
/// - Someday/Maybe items
/// - Reference items with tags
/// - Different task statuses and dates
/// </summary>
public static class ComprehensiveSeedData
{
    public static void Seed(GTDDbContext context)
    {
        var now = DateTime.UtcNow;
        var baseDate = new DateTime(now.Year, now.Month, now.Day, 0, 0, 0, DateTimeKind.Utc);

        // ===== INBOX ITEMS =====
        var inboxItems = new List<InboxItem>
        {
            // Unprocessed items
            new InboxItem
            {
                Id = 1001,
                Title = "Review quarterly budget report",
                Description = "Q1 financials need review before board meeting",
                Type = InboxItemType.Note,
                CapturedAt = baseDate.AddHours(-3),
                IsProcessed = false
            },
            new InboxItem
            {
                Id = 1002,
                Title = "Call dentist office",
                Description = "Schedule annual cleaning appointment",
                Type = InboxItemType.Note,
                CapturedAt = baseDate.AddHours(-2),
                IsProcessed = false
            },
            new InboxItem
            {
                Id = 1003,
                Title = "Research vacation destinations",
                Description = "Looking for ideas for summer trip - maybe Europe?",
                Type = InboxItemType.Note,
                CapturedAt = baseDate.AddHours(-1),
                IsProcessed = false
            },
            new InboxItem
            {
                Id = 1004,
                Title = "https://learn.microsoft.com/aspnet/core/blazor",
                Description = "Blazor Server best practices article",
                Type = InboxItemType.Link,
                SourcePath = "https://learn.microsoft.com/aspnet/core/blazor",
                CapturedAt = baseDate,
                IsProcessed = false
            },
            new InboxItem
            {
                Id = 1005,
                Title = "Meeting notes from yesterday",
                Description = "Action items from team standup",
                Type = InboxItemType.FileReference,
                SourcePath = "/documents/meeting-notes-2024-12-08.pdf",
                CapturedAt = baseDate.AddHours(-12),
                IsProcessed = false
            },
            // Processed items (for reference)
            new InboxItem
            {
                Id = 1006,
                Title = "Fix broken garage door",
                Type = InboxItemType.Note,
                CapturedAt = baseDate.AddDays(-10),
                IsProcessed = true,
                ProcessingOutcome = ProcessingOutcome.ConvertedToAction,
                ProcessedAt = baseDate.AddDays(-9),
                ResultingActionItemId = 3001
            }
        };

        context.InboxItems.AddRange(inboxItems);

        // ===== PROJECTS =====
        var projects = new List<Project>
        {
            new Project
            {
                Id = 2001,
                Title = "Home Office Organization",
                Description = "Complete overhaul of home office space",
                DesiredOutcome = "Clean, organized office with everything in its place",
                Status = ProjectStatus.Active,
                Priority = Priority.Normal,
                StartDate = baseDate.AddDays(-7),
                DueDate = baseDate.AddDays(14),
                CreatedAt = baseDate.AddDays(-10)
            },
            new Project
            {
                Id = 2002,
                Title = "Website Redesign",
                Description = "Modernize company website with new design system",
                DesiredOutcome = "Live website with new design, improved UX, and mobile responsiveness",
                Status = ProjectStatus.Active,
                Priority = Priority.High,
                StartDate = baseDate.AddDays(-5),
                Deadline = baseDate.AddDays(30),
                CreatedAt = baseDate.AddDays(-8)
            },
            new Project
            {
                Id = 2003,
                Title = "Learn Spanish",
                Description = "Personal goal to become conversational in Spanish",
                DesiredOutcome = "Can hold basic conversations and read simple texts",
                Status = ProjectStatus.Active,
                Priority = Priority.Low,
                CreatedAt = baseDate.AddDays(-20)
            },
            new Project
            {
                Id = 2004,
                Title = "Kitchen Renovation",
                Description = "Major kitchen remodel - planning phase",
                DesiredOutcome = "New kitchen with updated appliances and layout",
                Status = ProjectStatus.OnHold,
                Priority = Priority.Normal,
                CreatedAt = baseDate.AddDays(-60)
            },
            new Project
            {
                Id = 2005,
                Title = "Q4 Marketing Campaign",
                Description = "Launch holiday marketing campaign",
                DesiredOutcome = "Campaign launched with all materials ready",
                Status = ProjectStatus.Completed,
                Priority = Priority.High,
                CompletedAt = baseDate.AddDays(-5),
                CreatedAt = baseDate.AddDays(-45)
            }
        };

        context.Projects.AddRange(projects);

        // ===== ACTION ITEMS =====
        var actions = new List<ActionItem>
        {
            // Home Office Organization project actions
            new ActionItem
            {
                Id = 3001,
                Title = "Fix broken garage door",
                Description = "Garage door won't close properly - needs repair",
                Status = ActionItemStatus.Active,
                Priority = Priority.High,
                ProjectId = 2001,
                ContextId = 4, // @home
                EnergyLevel = EnergyLevel.Medium,
                EstimatedMinutes = 60,
                IsNextAction = true,
                DueDate = baseDate.AddDays(3),
                CreatedAt = baseDate.AddDays(-9),
                SourceInboxItemId = 1006
            },
            new ActionItem
            {
                Id = 3002,
                Title = "Sort through desk drawers",
                Description = "Remove old papers and organize supplies",
                Status = ActionItemStatus.Active,
                Priority = Priority.Normal,
                ProjectId = 2001,
                ContextId = 4, // @home
                EnergyLevel = EnergyLevel.Low,
                EstimatedMinutes = 30,
                IsNextAction = false,
                CreatedAt = baseDate.AddDays(-7)
            },
            new ActionItem
            {
                Id = 3003,
                Title = "Buy desk organizer",
                Description = "Get a new organizer for pens and supplies",
                Status = ActionItemStatus.Active,
                Priority = Priority.Normal,
                ProjectId = 2001,
                ContextId = 3, // @errands
                EnergyLevel = EnergyLevel.Low,
                EstimatedMinutes = 15,
                IsNextAction = false,
                CreatedAt = baseDate.AddDays(-6)
            },
            new ActionItem
            {
                Id = 3004,
                Title = "Install new lighting",
                Description = "Replace old desk lamp with LED panel",
                Status = ActionItemStatus.Active,
                Priority = Priority.Low,
                ProjectId = 2001,
                ContextId = 4, // @home
                EnergyLevel = EnergyLevel.Medium,
                EstimatedMinutes = 45,
                IsNextAction = false,
                StartDate = baseDate.AddDays(2), // Can't start until garage door is fixed
                CreatedAt = baseDate.AddDays(-5)
            },
            // Website Redesign project actions
            new ActionItem
            {
                Id = 3005,
                Title = "Create design mockups",
                Description = "Design new homepage and key pages in Figma",
                Status = ActionItemStatus.Active,
                Priority = Priority.High,
                ProjectId = 2002,
                ContextId = 1, // @computer
                EnergyLevel = EnergyLevel.High,
                EstimatedMinutes = 240,
                IsNextAction = true,
                Deadline = baseDate.AddDays(5),
                CreatedAt = baseDate.AddDays(-5)
            },
            new ActionItem
            {
                Id = 3006,
                Title = "Review mockups with team",
                Description = "Get feedback on design direction",
                Status = ActionItemStatus.Active,
                Priority = Priority.High,
                ProjectId = 2002,
                ContextId = 5, // @office
                EnergyLevel = EnergyLevel.Medium,
                EstimatedMinutes = 60,
                IsNextAction = false,
                StartDate = baseDate.AddDays(6), // After mockups are done
                CreatedAt = baseDate.AddDays(-4)
            },
            new ActionItem
            {
                Id = 3007,
                Title = "Implement responsive navigation",
                Description = "Build mobile-friendly navigation component",
                Status = ActionItemStatus.Active,
                Priority = Priority.High,
                ProjectId = 2002,
                ContextId = 1, // @computer
                EnergyLevel = EnergyLevel.High,
                EstimatedMinutes = 180,
                IsNextAction = false,
                StartDate = baseDate.AddDays(7), // After review
                CreatedAt = baseDate.AddDays(-3)
            },
            // Learn Spanish project actions
            new ActionItem
            {
                Id = 3008,
                Title = "Complete Duolingo lesson",
                Description = "Daily Spanish practice - 15 minutes",
                Status = ActionItemStatus.Active,
                Priority = Priority.Low,
                ProjectId = 2003,
                ContextId = 1, // @computer
                EnergyLevel = EnergyLevel.Low,
                EstimatedMinutes = 15,
                IsNextAction = true,
                CreatedAt = baseDate.AddDays(-1)
            },
            new ActionItem
            {
                Id = 3009,
                Title = "Watch Spanish TV show",
                Description = "Watch one episode with Spanish subtitles",
                Status = ActionItemStatus.Active,
                Priority = Priority.Low,
                ProjectId = 2003,
                ContextId = 4, // @home
                EnergyLevel = EnergyLevel.Low,
                EstimatedMinutes = 45,
                IsNextAction = false,
                CreatedAt = baseDate.AddDays(-1)
            },
            // Standalone actions (no project)
            new ActionItem
            {
                Id = 3010,
                Title = "Schedule dentist appointment",
                Description = "Call to book annual cleaning",
                Status = ActionItemStatus.Active,
                Priority = Priority.Normal,
                ContextId = 2, // @phone
                EnergyLevel = EnergyLevel.Low,
                EstimatedMinutes = 10,
                IsNextAction = true,
                CreatedAt = baseDate.AddDays(-2)
            },
            new ActionItem
            {
                Id = 3011,
                Title = "Review quarterly budget",
                Description = "Check Q1 financials before board meeting",
                Status = ActionItemStatus.Active,
                Priority = Priority.High,
                ContextId = 1, // @computer
                EnergyLevel = EnergyLevel.Medium,
                EstimatedMinutes = 90,
                IsNextAction = true,
                Deadline = baseDate.AddDays(2),
                CreatedAt = baseDate.AddDays(-1)
            },
            new ActionItem
            {
                Id = 3012,
                Title = "Buy groceries",
                Description = "Weekly grocery shopping",
                Status = ActionItemStatus.Active,
                Priority = Priority.Normal,
                ContextId = 3, // @errands
                EnergyLevel = EnergyLevel.Low,
                EstimatedMinutes = 45,
                IsNextAction = true,
                CreatedAt = baseDate.AddDays(-1)
            },
            // Actions with different statuses
            new ActionItem
            {
                Id = 3013,
                Title = "Write blog post about GTD",
                Description = "Share experience using Getting Things Done methodology",
                Status = ActionItemStatus.Waiting,
                Priority = Priority.Normal,
                ContextId = 1, // @computer
                EnergyLevel = EnergyLevel.Medium,
                EstimatedMinutes = 120,
                IsNextAction = false,
                WaitingFor = "Editor feedback on outline",
                WaitingStartedAt = baseDate.AddDays(-3),
                CreatedAt = baseDate.AddDays(-5)
            },
            new ActionItem
            {
                Id = 3014,
                Title = "Update resume",
                Description = "Add recent projects and skills",
                Status = ActionItemStatus.Completed,
                Priority = Priority.Normal,
                ContextId = 1, // @computer
                EnergyLevel = EnergyLevel.Medium,
                EstimatedMinutes = 60,
                IsNextAction = false,
                CompletedAt = baseDate.AddDays(-2),
                CreatedAt = baseDate.AddDays(-7)
            },
            new ActionItem
            {
                Id = 3015,
                Title = "Research vacation destinations",
                Description = "Look into European destinations for summer trip",
                Status = ActionItemStatus.Active,
                Priority = Priority.Low,
                ContextId = 1, // @computer
                EnergyLevel = EnergyLevel.Low,
                EstimatedMinutes = 60,
                IsNextAction = true,
                StartDate = baseDate.AddDays(5), // Not available yet
                CreatedAt = baseDate.AddDays(-1)
            }
        };

        context.ActionItems.AddRange(actions);

        // ===== TASK DEPENDENCIES =====
        // Garage door must be fixed before installing lighting
        var dependencies = new List<TaskDependency>
        {
            new TaskDependency
            {
                DependentTaskId = 3004, // Install new lighting
                PrerequisiteTaskId = 3001, // Fix broken garage door
                CreatedAt = baseDate.AddDays(-5)
            },
            // Website redesign dependencies
            new TaskDependency
            {
                DependentTaskId = 3006, // Review mockups
                PrerequisiteTaskId = 3005, // Create design mockups
                CreatedAt = baseDate.AddDays(-4)
            },
            new TaskDependency
            {
                DependentTaskId = 3007, // Implement responsive navigation
                PrerequisiteTaskId = 3006, // Review mockups
                CreatedAt = baseDate.AddDays(-3)
            }
        };

        context.TaskDependencies.AddRange(dependencies);

        // ===== SOMEDAY/MAYBE ITEMS =====
        var somedayItems = new List<SomedayMaybeItem>
        {
            new SomedayMaybeItem
            {
                Id = 4001,
                Title = "Learn to play guitar",
                Description = "Always wanted to learn - maybe take lessons?",
                Category = "Personal Development",
                ReviewDate = baseDate.AddDays(30),
                CreatedAt = baseDate.AddDays(-30)
            },
            new SomedayMaybeItem
            {
                Id = 4002,
                Title = "Start a blog",
                Description = "Share thoughts on productivity and software development",
                Category = "Creative Projects",
                ReviewDate = baseDate.AddDays(60),
                CreatedAt = baseDate.AddDays(-20)
            },
            new SomedayMaybeItem
            {
                Id = 4003,
                Title = "Visit Japan",
                Description = "Dream vacation destination - need to save up",
                Category = "Travel",
                ReviewDate = baseDate.AddDays(90),
                CreatedAt = baseDate.AddDays(-15)
            }
        };

        context.SomedayMaybeItems.AddRange(somedayItems);

        // ===== REFERENCE ITEMS =====
        var tags = new List<Tag>
        {
            new Tag { Id = 5001, Name = "work", CreatedAt = baseDate.AddDays(-10) },
            new Tag { Id = 5002, Name = "research", CreatedAt = baseDate.AddDays(-10) },
            new Tag { Id = 5003, Name = "design", CreatedAt = baseDate.AddDays(-8) },
            new Tag { Id = 5004, Name = "productivity", CreatedAt = baseDate.AddDays(-5) }
        };

        context.Tags.AddRange(tags);

        var referenceItems = new List<ReferenceItem>
        {
            new ReferenceItem
            {
                Id = 6001,
                Title = "Blazor Server Best Practices",
                Description = "Microsoft documentation on Blazor Server patterns",
                FilePath = "https://learn.microsoft.com/aspnet/core/blazor",
                CreatedAt = baseDate.AddDays(-5)
            },
            new ReferenceItem
            {
                Id = 6002,
                Title = "GTD Methodology Overview",
                Description = "Getting Things Done system explained",
                FilePath = "/documents/gtd-overview.pdf",
                CreatedAt = baseDate.AddDays(-10)
            }
        };

        context.ReferenceItems.AddRange(referenceItems);

        // Link tags to reference items
        var referenceTags = new List<ReferenceTag>
        {
            new ReferenceTag { ReferenceItemId = 6001, TagId = 5001 }, // work
            new ReferenceTag { ReferenceItemId = 6001, TagId = 5002 }, // research
            new ReferenceTag { ReferenceItemId = 6001, TagId = 5003 }, // design
            new ReferenceTag { ReferenceItemId = 6002, TagId = 5004 } // productivity
        };

        context.ReferenceTags.AddRange(referenceTags);
    }
}
