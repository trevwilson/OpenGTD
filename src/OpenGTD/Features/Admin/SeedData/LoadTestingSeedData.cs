using OpenGTD.Features.Actions;
using OpenGTD.Features.Inbox;
using OpenGTD.Features.Projects;
using OpenGTD.Features.Reference;
using OpenGTD.Features.SomedayMaybe;
using OpenGTD.Shared;
using OpenGTD.Shared.Persistence;

namespace OpenGTD.Features.Admin.SeedData;

/// <summary>
/// Seed data for load/performance testing with high volume:
/// - 500 inbox items
/// - 50 projects
/// - 1000 action items
/// - 200 someday/maybe items
/// - 200 reference items
/// </summary>
public static class LoadTestingSeedData
{
    private static readonly string[] TaskPrefixes =
    [
        "Review", "Update", "Fix", "Implement", "Research", "Schedule", "Call", "Email",
        "Complete", "Prepare", "Organize", "Plan", "Document", "Test", "Deploy", "Configure",
        "Analyze", "Create", "Design", "Refactor", "Optimize", "Debug", "Monitor", "Backup"
    ];

    private static readonly string[] TaskSubjects =
    [
        "quarterly report", "user authentication", "database migration", "API endpoints",
        "frontend components", "deployment pipeline", "security audit", "performance metrics",
        "client presentation", "team meeting", "budget forecast", "vendor contract",
        "marketing campaign", "user feedback", "code review", "documentation",
        "integration tests", "load balancer", "cache strategy", "error handling",
        "logging system", "notification service", "payment gateway", "search functionality"
    ];

    private static readonly string[] Categories =
    [
        "Travel", "Learning", "Home Improvement", "Career", "Health", "Hobbies", "Financial", "Personal"
    ];

    public static void Seed(GTDDbContext context)
    {
        var now = DateTime.UtcNow;
        var baseDate = new DateTime(now.Year, now.Month, now.Day, 0, 0, 0, DateTimeKind.Utc);
        var random = new Random(42); // Fixed seed for reproducibility

        // ===== INBOX ITEMS (500) =====
        var inboxItems = new List<InboxItem>();
        for (int i = 0; i < 500; i++)
        {
            var prefix = TaskPrefixes[random.Next(TaskPrefixes.Length)];
            var subject = TaskSubjects[random.Next(TaskSubjects.Length)];
            inboxItems.Add(new InboxItem
            {
                Id = Guid.NewGuid(),
                Title = $"{prefix} {subject} #{i + 1}",
                Description = i % 3 == 0 ? $"Details for task #{i + 1} - captured from various sources" : null,
                Type = (InboxItemType)(i % 3),
                CapturedAt = baseDate.AddHours(-i)
            });
        }
        context.InboxItems.AddRange(inboxItems);

        // ===== PROJECTS (50) =====
        var projects = new List<Project>();
        for (int i = 0; i < 50; i++)
        {
            var status = i < 35 ? ProjectStatus.Active : (i < 45 ? ProjectStatus.OnHold : ProjectStatus.Completed);
            projects.Add(new Project
            {
                Id = Guid.NewGuid(),
                Title = $"Project {i + 1}: {TaskSubjects[i % TaskSubjects.Length]}",
                Description = $"This is project #{i + 1} for load testing purposes",
                Status = status,
                Priority = (Priority)((i % 3) + 1),  // 1=Low, 2=Normal, 3=High
                Deadline = i % 4 == 0 ? baseDate.AddDays(random.Next(14, 90)) : null,
                CompletedAt = status == ProjectStatus.Completed ? baseDate.AddDays(-random.Next(1, 30)) : null,
                CreatedAt = baseDate.AddDays(-random.Next(1, 180))
            });
        }
        context.Projects.AddRange(projects);

        // ===== ACTION ITEMS (1000) =====
        var actions = new List<ActionItem>();
        var projectIds = projects.Select(p => p.Id).ToArray();
        // Query existing contexts from database for FK references
        var contextIds = context.Contexts.Select(c => c.Id).ToArray();

        for (int i = 0; i < 1000; i++)
        {
            var prefix = TaskPrefixes[random.Next(TaskPrefixes.Length)];
            var subject = TaskSubjects[random.Next(TaskSubjects.Length)];
            var status = i < 700 ? ActionItemStatus.Active : (i < 850 ? ActionItemStatus.Waiting : ActionItemStatus.Completed);
            var hasDeadline = i % 5 == 0;
            var hasStartDate = i % 10 == 0;
            var hasProject = i % 3 != 0;

            // Generate deadline first (only future dates to avoid past-due on seed)
            DateTime? deadline = hasDeadline ? baseDate.AddDays(random.Next(3, 60)) : null;

            // StartDate must be before Deadline if both exist
            DateTime? startDate = null;
            if (hasStartDate)
            {
                if (deadline.HasValue)
                {
                    // Set StartDate a few days before deadline
                    var daysBefore = random.Next(1, Math.Max(2, (int)(deadline.Value - baseDate).TotalDays - 1));
                    startDate = baseDate.AddDays(daysBefore);
                }
                else
                {
                    // No deadline, just set a future start date
                    startDate = baseDate.AddDays(random.Next(1, 14));
                }
            }

            actions.Add(new ActionItem
            {
                Id = Guid.NewGuid(),
                Title = $"{prefix} {subject} #{i + 1}",
                Description = i % 2 == 0 ? $"Description for action #{i + 1}" : null,
                Status = status,
                Priority = (Priority)((i % 3) + 1),  // 1=Low, 2=Normal, 3=High
                ProjectId = hasProject ? projectIds[i % projectIds.Length] : null,
                ContextId = contextIds.Length > 0 ? contextIds[i % contextIds.Length] : null,
                EnergyLevel = i % 4 == 0 ? (EnergyLevel)(i % 3) : null,
                EstimatedMinutes = i % 3 == 0 ? (i % 4 + 1) * 15 : null,
                IsNextAction = status == ActionItemStatus.Active && i % 4 == 0,
                Deadline = deadline,
                StartDate = startDate,
                WaitingFor = status == ActionItemStatus.Waiting ? $"Waiting on response #{i}" : null,
                WaitingStartedAt = status == ActionItemStatus.Waiting ? baseDate.AddDays(-random.Next(1, 14)) : null,
                CompletedAt = status == ActionItemStatus.Completed ? baseDate.AddDays(-random.Next(1, 30)) : null,
                CreatedAt = baseDate.AddDays(-random.Next(1, 90))
            });
        }
        context.ActionItems.AddRange(actions);

        // ===== SOMEDAY/MAYBE ITEMS (200) =====
        var somedayItems = new List<SomedayMaybeItem>();
        for (int i = 0; i < 200; i++)
        {
            var hasReviewDate = i % 3 == 0;
            somedayItems.Add(new SomedayMaybeItem
            {
                Id = Guid.NewGuid(),
                Title = $"Someday idea #{i + 1}: {TaskSubjects[i % TaskSubjects.Length]}",
                Description = i % 2 == 0 ? $"Maybe explore this later - idea #{i + 1}" : null,
                Category = i % 4 == 0 ? Categories[i % Categories.Length] : null,
                ReviewDate = hasReviewDate ? baseDate.AddDays(random.Next(-30, 90)) : null,
                CreatedAt = baseDate.AddDays(-random.Next(1, 180))
            });
        }
        context.SomedayMaybeItems.AddRange(somedayItems);

        // ===== TAGS (20) =====
        var tags = new List<Tag>();
        var tagNames = new[] { "Important", "Archive", "Review", "Personal", "Work", "Finance", "Health", "Tech",
                               "Legal", "Travel", "Home", "Education", "Reference", "Templates", "Guides",
                               "Policies", "Contracts", "Reports", "Notes", "Resources" };
        for (int i = 0; i < 20; i++)
        {
            tags.Add(new Tag
            {
                Id = Guid.NewGuid(),
                Name = tagNames[i],
                Description = $"Tag for {tagNames[i].ToLower()} items"
            });
        }
        context.Tags.AddRange(tags);

        // ===== REFERENCE ITEMS (200) =====
        var referenceItems = new List<ReferenceItem>();
        for (int i = 0; i < 200; i++)
        {
            referenceItems.Add(new ReferenceItem
            {
                Id = Guid.NewGuid(),
                Title = $"Reference #{i + 1}: {TaskSubjects[i % TaskSubjects.Length]}",
                Description = i % 2 == 0 ? $"Reference material for item #{i + 1}" : null,
                FilePath = i % 3 == 0 ? $"/documents/ref-{i + 1}.pdf" : null,
                CreatedAt = baseDate.AddDays(-random.Next(1, 365))
            });
        }
        context.ReferenceItems.AddRange(referenceItems);

        // ===== REFERENCE TAGS (400 associations) =====
        var referenceTags = new List<ReferenceTag>();
        var tagIds = tags.Select(t => t.Id).ToArray();
        for (int i = 0; i < 200; i++)
        {
            // Each reference gets 1-3 tags
            var numTags = (i % 3) + 1;
            for (int j = 0; j < numTags; j++)
            {
                referenceTags.Add(new ReferenceTag
                {
                    ReferenceItemId = referenceItems[i].Id,
                    TagId = tagIds[(i + j) % tagIds.Length]
                });
            }
        }
        context.ReferenceTags.AddRange(referenceTags);
    }
}
