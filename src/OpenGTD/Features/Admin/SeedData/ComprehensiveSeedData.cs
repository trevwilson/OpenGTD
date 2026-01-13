using OpenGTD.Features.Actions;
using OpenGTD.Features.Actions.Dependencies;
using OpenGTD.Features.Inbox;
using OpenGTD.Features.Projects;
using OpenGTD.Features.Reference;
using OpenGTD.Features.SomedayMaybe;
using OpenGTD.Shared;
using OpenGTD.Shared.Persistence;

namespace OpenGTD.Features.Admin.SeedData;

/// <summary>
/// Comprehensive seed data covering a wide variety of scenarios:
/// - Multiple projects with different statuses
/// - Action items with dependencies
/// - Various contexts, priorities, energy levels
/// - Inbox items awaiting processing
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
        // Note: Processed items are deleted, so we only seed unprocessed items
        var inboxItems = new List<InboxItem>
        {
            new InboxItem
            {
                Id = Guid.NewGuid(),
                Title = "Review quarterly budget report",
                Description = "Q1 financials need review before board meeting",
                Type = InboxItemType.Note,
                CapturedAt = baseDate.AddHours(-3)
            },
            new InboxItem
            {
                Id = Guid.NewGuid(),
                Title = "Call dentist office",
                Description = "Schedule annual cleaning appointment",
                Type = InboxItemType.Note,
                CapturedAt = baseDate.AddHours(-2)
            },
            new InboxItem
            {
                Id = Guid.NewGuid(),
                Title = "Research vacation destinations",
                Description = "Looking for ideas for summer trip - maybe Europe?",
                Type = InboxItemType.Note,
                CapturedAt = baseDate.AddHours(-1)
            },
            new InboxItem
            {
                Id = Guid.NewGuid(),
                Title = "https://learn.microsoft.com/aspnet/core/blazor",
                Description = "Blazor Server best practices article",
                Type = InboxItemType.Link,
                SourcePath = "https://learn.microsoft.com/aspnet/core/blazor",
                CapturedAt = baseDate
            },
            new InboxItem
            {
                Id = Guid.NewGuid(),
                Title = "Meeting notes from yesterday",
                Description = "Action items from team standup",
                Type = InboxItemType.FileReference,
                SourcePath = "/documents/meeting-notes-2024-12-08.pdf",
                CapturedAt = baseDate.AddHours(-12)
            }
        };

        context.InboxItems.AddRange(inboxItems);

        // ===== PROJECTS =====
        // Define projects individually so we can reference their IDs in actions
        var projectHomeOffice = new Project
        {
            Id = Guid.NewGuid(),
            Title = "Home Office Organization",
            Description = "Complete overhaul of home office space",
            DesiredOutcome = "Clean, organized office with everything in its place",
            Status = ProjectStatus.Active,
            Priority = Priority.Normal,
            StartDate = baseDate.AddDays(-7),
            DueDate = baseDate.AddDays(14),
            CreatedAt = baseDate.AddDays(-10)
        };

        var projectWebsiteRedesign = new Project
        {
            Id = Guid.NewGuid(),
            Title = "Website Redesign",
            Description = "Modernize company website with new design system",
            DesiredOutcome = "Live website with new design, improved UX, and mobile responsiveness",
            Status = ProjectStatus.Active,
            Priority = Priority.High,
            StartDate = baseDate.AddDays(-5),
            Deadline = baseDate.AddDays(30),
            CreatedAt = baseDate.AddDays(-8)
        };

        var projectLearnSpanish = new Project
        {
            Id = Guid.NewGuid(),
            Title = "Learn Spanish",
            Description = "Personal goal to become conversational in Spanish",
            DesiredOutcome = "Can hold basic conversations and read simple texts",
            Status = ProjectStatus.Active,
            Priority = Priority.Low,
            CreatedAt = baseDate.AddDays(-20)
        };

        var projectKitchenRenovation = new Project
        {
            Id = Guid.NewGuid(),
            Title = "Kitchen Renovation",
            Description = "Major kitchen remodel - planning phase",
            DesiredOutcome = "New kitchen with updated appliances and layout",
            Status = ProjectStatus.OnHold,
            Priority = Priority.Normal,
            CreatedAt = baseDate.AddDays(-60)
        };

        var projectQ4Marketing = new Project
        {
            Id = Guid.NewGuid(),
            Title = "Q4 Marketing Campaign",
            Description = "Launch holiday marketing campaign",
            DesiredOutcome = "Campaign launched with all materials ready",
            Status = ProjectStatus.Completed,
            Priority = Priority.High,
            CompletedAt = baseDate.AddDays(-5),
            CreatedAt = baseDate.AddDays(-45)
        };

        var projects = new List<Project>
        {
            projectHomeOffice,
            projectWebsiteRedesign,
            projectLearnSpanish,
            projectKitchenRenovation,
            projectQ4Marketing
        };

        context.Projects.AddRange(projects);

        // ===== ACTION ITEMS =====
        // Define context GUIDs from seed data
        var contextComputer = Guid.Parse("10000000-0000-0000-0000-000000000001");
        var contextPhone = Guid.Parse("10000000-0000-0000-0000-000000000002");
        var contextErrands = Guid.Parse("10000000-0000-0000-0000-000000000003");
        var contextHome = Guid.Parse("10000000-0000-0000-0000-000000000004");
        var contextOffice = Guid.Parse("10000000-0000-0000-0000-000000000005");

        // Define actions that are involved in dependencies as named variables
        // Home Office Organization project actions
        var actionFixGarageDoor = new ActionItem
        {
            Id = Guid.NewGuid(),
            Title = "Fix broken garage door",
            Description = "Garage door won't close properly - needs repair",
            Status = ActionItemStatus.Active,
            Priority = Priority.High,
            ProjectId = projectHomeOffice.Id,
            ContextId = contextHome,
            EnergyLevel = EnergyLevel.Medium,
            EstimatedMinutes = 60,
            IsNextAction = true,
            DueDate = baseDate.AddDays(3),
            CreatedAt = baseDate.AddDays(-9)
        };

        var actionInstallLighting = new ActionItem
        {
            Id = Guid.NewGuid(),
            Title = "Install new lighting",
            Description = "Replace old desk lamp with LED panel",
            Status = ActionItemStatus.Active,
            Priority = Priority.Low,
            ProjectId = projectHomeOffice.Id,
            ContextId = contextHome,
            EnergyLevel = EnergyLevel.Medium,
            EstimatedMinutes = 45,
            IsNextAction = false,
            StartDate = baseDate.AddDays(2), // Can't start until garage door is fixed
            CreatedAt = baseDate.AddDays(-5)
        };

        // Website Redesign project actions with dependencies
        var actionCreateMockups = new ActionItem
        {
            Id = Guid.NewGuid(),
            Title = "Create design mockups",
            Description = "Design new homepage and key pages in Figma",
            Status = ActionItemStatus.Active,
            Priority = Priority.High,
            ProjectId = projectWebsiteRedesign.Id,
            ContextId = contextComputer,
            EnergyLevel = EnergyLevel.High,
            EstimatedMinutes = 240,
            IsNextAction = true,
            Deadline = baseDate.AddDays(5),
            CreatedAt = baseDate.AddDays(-5)
        };

        var actionReviewMockups = new ActionItem
        {
            Id = Guid.NewGuid(),
            Title = "Review mockups with team",
            Description = "Get feedback on design direction",
            Status = ActionItemStatus.Active,
            Priority = Priority.High,
            ProjectId = projectWebsiteRedesign.Id,
            ContextId = contextOffice,
            EnergyLevel = EnergyLevel.Medium,
            EstimatedMinutes = 60,
            IsNextAction = false,
            StartDate = baseDate.AddDays(6), // After mockups are done
            CreatedAt = baseDate.AddDays(-4)
        };

        var actionImplementNav = new ActionItem
        {
            Id = Guid.NewGuid(),
            Title = "Implement responsive navigation",
            Description = "Build mobile-friendly navigation component",
            Status = ActionItemStatus.Active,
            Priority = Priority.High,
            ProjectId = projectWebsiteRedesign.Id,
            ContextId = contextComputer,
            EnergyLevel = EnergyLevel.High,
            EstimatedMinutes = 180,
            IsNextAction = false,
            StartDate = baseDate.AddDays(7), // After review
            CreatedAt = baseDate.AddDays(-3)
        };

        var actions = new List<ActionItem>
        {
            actionFixGarageDoor,
            new ActionItem
            {
                Id = Guid.NewGuid(),
                Title = "Sort through desk drawers",
                Description = "Remove old papers and organize supplies",
                Status = ActionItemStatus.Active,
                Priority = Priority.Normal,
                ProjectId = projectHomeOffice.Id,
                ContextId = contextHome,
                EnergyLevel = EnergyLevel.Low,
                EstimatedMinutes = 30,
                IsNextAction = false,
                CreatedAt = baseDate.AddDays(-7)
            },
            new ActionItem
            {
                Id = Guid.NewGuid(),
                Title = "Buy desk organizer",
                Description = "Get a new organizer for pens and supplies",
                Status = ActionItemStatus.Active,
                Priority = Priority.Normal,
                ProjectId = projectHomeOffice.Id,
                ContextId = contextErrands,
                EnergyLevel = EnergyLevel.Low,
                EstimatedMinutes = 15,
                IsNextAction = false,
                CreatedAt = baseDate.AddDays(-6)
            },
            actionInstallLighting,
            actionCreateMockups,
            actionReviewMockups,
            actionImplementNav,
            // Learn Spanish project actions
            new ActionItem
            {
                Id = Guid.NewGuid(),
                Title = "Complete Duolingo lesson",
                Description = "Daily Spanish practice - 15 minutes",
                Status = ActionItemStatus.Active,
                Priority = Priority.Low,
                ProjectId = projectLearnSpanish.Id,
                ContextId = contextComputer,
                EnergyLevel = EnergyLevel.Low,
                EstimatedMinutes = 15,
                IsNextAction = true,
                CreatedAt = baseDate.AddDays(-1)
            },
            new ActionItem
            {
                Id = Guid.NewGuid(),
                Title = "Watch Spanish TV show",
                Description = "Watch one episode with Spanish subtitles",
                Status = ActionItemStatus.Active,
                Priority = Priority.Low,
                ProjectId = projectLearnSpanish.Id,
                ContextId = contextHome,
                EnergyLevel = EnergyLevel.Low,
                EstimatedMinutes = 45,
                IsNextAction = false,
                CreatedAt = baseDate.AddDays(-1)
            },
            // Standalone actions (no project)
            new ActionItem
            {
                Id = Guid.NewGuid(),
                Title = "Schedule dentist appointment",
                Description = "Call to book annual cleaning",
                Status = ActionItemStatus.Active,
                Priority = Priority.Normal,
                ContextId = contextPhone,
                EnergyLevel = EnergyLevel.Low,
                EstimatedMinutes = 10,
                IsNextAction = true,
                CreatedAt = baseDate.AddDays(-2)
            },
            new ActionItem
            {
                Id = Guid.NewGuid(),
                Title = "Review quarterly budget",
                Description = "Check Q1 financials before board meeting",
                Status = ActionItemStatus.Active,
                Priority = Priority.High,
                ContextId = contextComputer,
                EnergyLevel = EnergyLevel.Medium,
                EstimatedMinutes = 90,
                IsNextAction = true,
                Deadline = baseDate.AddDays(2),
                CreatedAt = baseDate.AddDays(-1)
            },
            new ActionItem
            {
                Id = Guid.NewGuid(),
                Title = "Buy groceries",
                Description = "Weekly grocery shopping",
                Status = ActionItemStatus.Active,
                Priority = Priority.Normal,
                ContextId = contextErrands,
                EnergyLevel = EnergyLevel.Low,
                EstimatedMinutes = 45,
                IsNextAction = true,
                CreatedAt = baseDate.AddDays(-1)
            },
            // Actions with different statuses
            new ActionItem
            {
                Id = Guid.NewGuid(),
                Title = "Write blog post about GTD",
                Description = "Share experience using Getting Things Done methodology",
                Status = ActionItemStatus.Waiting,
                Priority = Priority.Normal,
                ContextId = contextComputer,
                EnergyLevel = EnergyLevel.Medium,
                EstimatedMinutes = 120,
                IsNextAction = false,
                WaitingFor = "Editor feedback on outline",
                WaitingStartedAt = baseDate.AddDays(-3),
                CreatedAt = baseDate.AddDays(-5)
            },
            new ActionItem
            {
                Id = Guid.NewGuid(),
                Title = "Update resume",
                Description = "Add recent projects and skills",
                Status = ActionItemStatus.Completed,
                Priority = Priority.Normal,
                ContextId = contextComputer,
                EnergyLevel = EnergyLevel.Medium,
                EstimatedMinutes = 60,
                IsNextAction = false,
                CompletedAt = baseDate.AddDays(-2),
                CreatedAt = baseDate.AddDays(-7)
            },
            new ActionItem
            {
                Id = Guid.NewGuid(),
                Title = "Research vacation destinations",
                Description = "Look into European destinations for summer trip",
                Status = ActionItemStatus.Active,
                Priority = Priority.Low,
                ContextId = contextComputer,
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
                DependentTaskId = actionInstallLighting.Id,
                PrerequisiteTaskId = actionFixGarageDoor.Id,
                CreatedAt = baseDate.AddDays(-5)
            },
            // Website redesign dependencies
            new TaskDependency
            {
                DependentTaskId = actionReviewMockups.Id,
                PrerequisiteTaskId = actionCreateMockups.Id,
                CreatedAt = baseDate.AddDays(-4)
            },
            new TaskDependency
            {
                DependentTaskId = actionImplementNav.Id,
                PrerequisiteTaskId = actionReviewMockups.Id,
                CreatedAt = baseDate.AddDays(-3)
            }
        };

        context.TaskDependencies.AddRange(dependencies);

        // ===== SOMEDAY/MAYBE ITEMS =====
        var somedayItems = new List<SomedayMaybeItem>
        {
            new SomedayMaybeItem
            {
                Id = Guid.NewGuid(),
                Title = "Learn to play guitar",
                Description = "Always wanted to learn - maybe take lessons?",
                Category = "Personal Development",
                ReviewDate = baseDate.AddDays(30),
                CreatedAt = baseDate.AddDays(-30)
            },
            new SomedayMaybeItem
            {
                Id = Guid.NewGuid(),
                Title = "Start a blog",
                Description = "Share thoughts on productivity and software development",
                Category = "Creative Projects",
                ReviewDate = baseDate.AddDays(60),
                CreatedAt = baseDate.AddDays(-20)
            },
            new SomedayMaybeItem
            {
                Id = Guid.NewGuid(),
                Title = "Visit Japan",
                Description = "Dream vacation destination - need to save up",
                Category = "Travel",
                ReviewDate = baseDate.AddDays(90),
                CreatedAt = baseDate.AddDays(-15)
            }
        };

        context.SomedayMaybeItems.AddRange(somedayItems);

        // ===== REFERENCE ITEMS =====
        // Define tags as named variables since they're referenced by ReferenceTags
        var tagWork = new Tag { Id = Guid.NewGuid(), Name = "work", CreatedAt = baseDate.AddDays(-10) };
        var tagResearch = new Tag { Id = Guid.NewGuid(), Name = "research", CreatedAt = baseDate.AddDays(-10) };
        var tagDesign = new Tag { Id = Guid.NewGuid(), Name = "design", CreatedAt = baseDate.AddDays(-8) };
        var tagProductivity = new Tag { Id = Guid.NewGuid(), Name = "productivity", CreatedAt = baseDate.AddDays(-5) };

        var tags = new List<Tag> { tagWork, tagResearch, tagDesign, tagProductivity };
        context.Tags.AddRange(tags);

        // Define reference items as named variables since they're referenced by ReferenceTags
        var refBlazor = new ReferenceItem
        {
            Id = Guid.NewGuid(),
            Title = "Blazor Server Best Practices",
            Description = "Microsoft documentation on Blazor Server patterns",
            FilePath = "https://learn.microsoft.com/aspnet/core/blazor",
            CreatedAt = baseDate.AddDays(-5)
        };

        var refGtd = new ReferenceItem
        {
            Id = Guid.NewGuid(),
            Title = "GTD Methodology Overview",
            Description = "Getting Things Done system explained",
            FilePath = "/documents/gtd-overview.pdf",
            CreatedAt = baseDate.AddDays(-10)
        };

        var referenceItems = new List<ReferenceItem> { refBlazor, refGtd };
        context.ReferenceItems.AddRange(referenceItems);

        // Link tags to reference items
        var referenceTags = new List<ReferenceTag>
        {
            new ReferenceTag { ReferenceItemId = refBlazor.Id, TagId = tagWork.Id },
            new ReferenceTag { ReferenceItemId = refBlazor.Id, TagId = tagResearch.Id },
            new ReferenceTag { ReferenceItemId = refBlazor.Id, TagId = tagDesign.Id },
            new ReferenceTag { ReferenceItemId = refGtd.Id, TagId = tagProductivity.Id }
        };

        context.ReferenceTags.AddRange(referenceTags);
    }
}
