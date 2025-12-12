using GTDApp.Features.Actions;
using GTDApp.Features.Inbox;
using GTDApp.Features.Projects;
using GTDApp.Shared;
using GTDApp.Shared.Persistence;

namespace GTDApp.Features.Admin.SeedData;

/// <summary>
/// Seed data optimized for UI testing with maximum visual variety:
/// - Many tasks with all priority levels
/// - All energy levels represented
/// - Various deadline states (overdue, today, this week, next month, none)
/// - Different title/description lengths
/// - Mix of contexts and projects
/// - Tasks with and without all optional fields
/// </summary>
public static class UITestingSeedData
{
    public static void Seed(GTDDbContext context)
    {
        var now = DateTime.UtcNow;
        var baseDate = new DateTime(now.Year, now.Month, now.Day, 0, 0, 0, DateTimeKind.Utc);

        // ===== INBOX ITEMS - Various types and lengths =====
        var inboxItems = new List<InboxItem>
        {
            // Short titles
            new() { Id = 8001, Title = "Call mom", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-1) },
            new() { Id = 8002, Title = "Buy milk", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-2) },
            new() { Id = 8003, Title = "Fix bug", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-3) },

            // Medium titles with descriptions
            new() { Id = 8004, Title = "Review pull request from Sarah", Description = "PR #234 for the auth refactor", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-4) },
            new() { Id = 8005, Title = "Book flight for conference", Description = "DevConf 2025 in Seattle, March 15-17", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-5) },

            // Long titles
            new() { Id = 8006, Title = "Research best practices for implementing real-time notifications in Blazor Server applications", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-6) },
            new() { Id = 8007, Title = "Schedule meeting with marketing team to discuss Q2 campaign strategy and budget allocation", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-7) },

            // Different types
            new() { Id = 8008, Title = "https://github.com/dotnet/aspnetcore/issues/12345", Description = "Interesting Blazor issue to track", Type = InboxItemType.Link, SourcePath = "https://github.com/dotnet/aspnetcore/issues/12345", CapturedAt = baseDate.AddHours(-8) },
            new() { Id = 8009, Title = "project-specs.pdf", Description = "New project requirements from client", Type = InboxItemType.FileReference, SourcePath = "/downloads/project-specs.pdf", CapturedAt = baseDate.AddHours(-9) },
            new() { Id = 8010, Title = "screenshot-2024-01-15.png", Type = InboxItemType.FileReference, SourcePath = "/screenshots/screenshot-2024-01-15.png", CapturedAt = baseDate.AddHours(-10) },

            // Many more for inbox stress testing
            new() { Id = 8011, Title = "Dentist appointment reminder", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-11) },
            new() { Id = 8012, Title = "Renew car registration", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-12) },
            new() { Id = 8013, Title = "Order birthday gift for Alex", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-13) },
            new() { Id = 8014, Title = "Review insurance policy", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-14) },
            new() { Id = 8015, Title = "Update LinkedIn profile", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-15) },
            new() { Id = 8016, Title = "Clean out garage", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-16) },
            new() { Id = 8017, Title = "Research new laptop options", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-17) },
            new() { Id = 8018, Title = "Set up automatic bill pay", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-18) },
            new() { Id = 8019, Title = "Plan weekend hiking trip", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-19) },
            new() { Id = 8020, Title = "Cancel unused subscriptions", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-20) },
            new() { Id = 8021, Title = "Back up photos to cloud", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-21) },
            new() { Id = 8022, Title = "Schedule HVAC maintenance", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-22) },
            new() { Id = 8023, Title = "Organize digital files", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-23) },
            new() { Id = 8024, Title = "Research meal prep services", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-24) },
            new() { Id = 8025, Title = "Update emergency contacts", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-2) },
            new() { Id = 8026, Title = "Review credit card rewards", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-2).AddHours(-1) },
            new() { Id = 8027, Title = "Plan team building activity", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-2).AddHours(-2) },
            new() { Id = 8028, Title = "Fix leaky faucet", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-3) },
            new() { Id = 8029, Title = "Learn keyboard shortcuts", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-3).AddHours(-5) },
            new() { Id = 8030, Title = "Create budget spreadsheet", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-4) },
            new() { Id = 8031, Title = "Research home security systems", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-5) },
            new() { Id = 8032, Title = "Sort through old emails", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-6) },
            new() { Id = 8033, Title = "Update address book", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-7) },
            new() { Id = 8034, Title = "Plan garden layout", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-8) },
            new() { Id = 8035, Title = "Research standing desk options", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-9) },
            new() { Id = 8036, Title = "Schedule annual physical", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-10) },
            new() { Id = 8037, Title = "Organize tax documents", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-11) },
            new() { Id = 8038, Title = "Research new recipes", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-12) },
            new() { Id = 8039, Title = "Update resume", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-13) },
            new() { Id = 8040, Title = "Clean out closet", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-14) },
        };

        context.InboxItems.AddRange(inboxItems);

        // ===== PROJECTS - Different statuses =====
        var projects = new List<Project>
        {
            new() { Id = 8101, Title = "Website Redesign", Description = "Complete overhaul of company website", Status = ProjectStatus.Active, Priority = Priority.High, Deadline = baseDate.AddDays(30), CreatedAt = baseDate.AddDays(-20) },
            new() { Id = 8102, Title = "Home Office Organization", Description = "Clean and organize home office space", Status = ProjectStatus.Active, Priority = Priority.Normal, CreatedAt = baseDate.AddDays(-15) },
            new() { Id = 8103, Title = "Learn Spanish", Description = "Become conversational in Spanish", Status = ProjectStatus.Active, Priority = Priority.Low, CreatedAt = baseDate.AddDays(-60) },
            new() { Id = 8104, Title = "Q1 Marketing Campaign", Description = "Plan and execute Q1 marketing", Status = ProjectStatus.Active, Priority = Priority.High, Deadline = baseDate.AddDays(45), CreatedAt = baseDate.AddDays(-10) },
            new() { Id = 8105, Title = "Kitchen Renovation", Description = "Major kitchen remodel", Status = ProjectStatus.OnHold, Priority = Priority.Normal, CreatedAt = baseDate.AddDays(-90) },
            new() { Id = 8106, Title = "Annual Report", Description = "Complete annual company report", Status = ProjectStatus.Completed, Priority = Priority.High, CompletedAt = baseDate.AddDays(-5), CreatedAt = baseDate.AddDays(-40) },
        };

        context.Projects.AddRange(projects);

        // ===== ACTION ITEMS - Maximum variety =====
        var actions = new List<ActionItem>
        {
            // === HIGH PRIORITY with various deadlines ===
            // Overdue
            new() { Id = 8201, Title = "Submit expense report", Description = "Q4 expenses need to be submitted ASAP", Status = ActionItemStatus.Active, Priority = Priority.High, ContextId = 1, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 30, IsNextAction = true, Deadline = baseDate.AddDays(-2), CreatedAt = baseDate.AddDays(-10) },
            // Due today
            new() { Id = 8202, Title = "Prepare presentation slides", Description = "Board meeting presentation for tomorrow", Status = ActionItemStatus.Active, Priority = Priority.High, ContextId = 1, EnergyLevel = EnergyLevel.High, EstimatedMinutes = 120, IsNextAction = true, Deadline = baseDate, CreatedAt = baseDate.AddDays(-3) },
            // Due this week
            new() { Id = 8203, Title = "Create design mockups", Description = "Design new homepage and key pages in Figma www.github.com", Status = ActionItemStatus.Active, Priority = Priority.High, ProjectId = 8101, ContextId = 1, EnergyLevel = EnergyLevel.High, EstimatedMinutes = 240, IsNextAction = true, Deadline = baseDate.AddDays(3), CreatedAt = baseDate.AddDays(-5) },
            // Due next week
            new() { Id = 8204, Title = "Review contract terms", Description = "Legal review of vendor agreement", Status = ActionItemStatus.Active, Priority = Priority.High, ContextId = 1, EnergyLevel = EnergyLevel.Medium, EstimatedMinutes = 60, IsNextAction = true, Deadline = baseDate.AddDays(8), CreatedAt = baseDate.AddDays(-2) },
            // Due next month
            new() { Id = 8205, Title = "Complete security audit", Description = "Annual security review and documentation", Status = ActionItemStatus.Active, Priority = Priority.High, ContextId = 1, EnergyLevel = EnergyLevel.High, EstimatedMinutes = 480, IsNextAction = false, Deadline = baseDate.AddDays(25), CreatedAt = baseDate.AddDays(-1) },

            // === NORMAL PRIORITY - Various states ===
            new() { Id = 8206, Title = "Schedule dentist appointment", Description = "Call to book annual cleaning", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = 2, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 10, IsNextAction = true, CreatedAt = baseDate.AddDays(-2) },
            new() { Id = 8207, Title = "Buy groceries", Description = "Weekly grocery shopping", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = 3, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 45, IsNextAction = true, CreatedAt = baseDate.AddDays(-1) },
            new() { Id = 8208, Title = "Email to review", Description = "Response needed for client inquiry", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = 2, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 10, IsNextAction = true, CreatedAt = baseDate.AddHours(-5) },
            new() { Id = 8209, Title = "Email to review", Description = "Follow up on partnership proposal", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = 2, EnergyLevel = EnergyLevel.Medium, EstimatedMinutes = 15, IsNextAction = true, CreatedAt = baseDate.AddHours(-3) },
            new() { Id = 8210, Title = "Sort through desk drawers", Description = "Remove old papers and organize supplies", Status = ActionItemStatus.Active, Priority = Priority.Normal, ProjectId = 8102, ContextId = 4, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 30, IsNextAction = false, CreatedAt = baseDate.AddDays(-7) },
            new() { Id = 8211, Title = "Buy desk organizer", Description = "Get a new organizer for pens and supplies", Status = ActionItemStatus.Active, Priority = Priority.Normal, ProjectId = 8102, ContextId = 3, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 15, IsNextAction = false, CreatedAt = baseDate.AddDays(-6) },

            // === LOW PRIORITY ===
            new() { Id = 8212, Title = "Complete Duolingo lesson", Description = "Daily Spanish practice - 15 minutes", Status = ActionItemStatus.Active, Priority = Priority.Low, ProjectId = 8103, ContextId = 1, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 15, IsNextAction = true, CreatedAt = baseDate.AddDays(-1) },
            new() { Id = 8213, Title = "Watch Spanish TV show", Description = "Watch one episode with Spanish subtitles", Status = ActionItemStatus.Active, Priority = Priority.Low, ProjectId = 8103, ContextId = 4, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 45, IsNextAction = false, CreatedAt = baseDate.AddDays(-1) },
            new() { Id = 8214, Title = "Organize digital photos", Description = "Sort and tag photos from last vacation", Status = ActionItemStatus.Active, Priority = Priority.Low, ContextId = 1, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 60, IsNextAction = false, CreatedAt = baseDate.AddDays(-5) },
            new() { Id = 8215, Title = "Research standing desks", Description = "Compare options and prices for home office upgrade", Status = ActionItemStatus.Active, Priority = Priority.Low, ProjectId = 8102, ContextId = 1, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 30, IsNextAction = false, CreatedAt = baseDate.AddDays(-3) },

            // === VARIOUS CONTEXTS ===
            // @computer
            new() { Id = 8216, Title = "ffmpeg.dll", Description = "Go to http://www.github.com", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = 1, EnergyLevel = EnergyLevel.High, EstimatedMinutes = 90, IsNextAction = true, CreatedAt = baseDate.AddDays(-2) },
            // @phone
            new() { Id = 8217, Title = "Call insurance company", Description = "Inquire about policy changes", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = 2, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 20, IsNextAction = false, CreatedAt = baseDate.AddDays(-4) },
            // @errands
            new() { Id = 8218, Title = "Return Amazon package", Description = "Drop off at UPS store", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = 3, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 15, IsNextAction = true, CreatedAt = baseDate.AddDays(-1) },
            // @home
            new() { Id = 8219, Title = "Fix leaky faucet", Description = "Kitchen sink has been dripping", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = 4, EnergyLevel = EnergyLevel.Medium, EstimatedMinutes = 45, IsNextAction = true, CreatedAt = baseDate.AddDays(-3) },
            // @office
            new() { Id = 8220, Title = "Team standup meeting", Description = "Daily sync with development team", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = 5, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 15, IsNextAction = true, CreatedAt = baseDate.AddDays(-1) },

            // === NO PROJECT, NO CONTEXT (edge cases) ===
            new() { Id = 8221, Title = "Random thought to process", Description = "Need to think about this more", Status = ActionItemStatus.Active, Priority = Priority.Low, EnergyLevel = EnergyLevel.Low, IsNextAction = false, CreatedAt = baseDate.AddDays(-1) },

            // === TASKS WITH START DATES (not yet available) ===
            new() { Id = 8222, Title = "Deploy to production", Description = "Release v2.0 to production servers - waiting for QA signoff", Status = ActionItemStatus.Active, Priority = Priority.High, ContextId = 1, EnergyLevel = EnergyLevel.High, EstimatedMinutes = 60, IsNextAction = false, StartDate = baseDate.AddDays(3), CreatedAt = baseDate.AddDays(-2) },
            new() { Id = 8223, Title = "Start kitchen renovation", Description = "Begin demolition work - permits pending", Status = ActionItemStatus.Active, Priority = Priority.Normal, ProjectId = 8105, ContextId = 4, EnergyLevel = EnergyLevel.High, EstimatedMinutes = 480, IsNextAction = false, StartDate = baseDate.AddDays(14), CreatedAt = baseDate.AddDays(-30) },

            // === WAITING FOR ===
            new() { Id = 8224, Title = "Receive client feedback", Description = "Waiting for design approval", Status = ActionItemStatus.Waiting, Priority = Priority.High, ProjectId = 8101, ContextId = 1, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 0, IsNextAction = false, WaitingFor = "Client review of mockups", WaitingStartedAt = baseDate.AddDays(-3), CreatedAt = baseDate.AddDays(-5) },
            new() { Id = 8225, Title = "Get quote from contractor", Description = "Bathroom tile replacement", Status = ActionItemStatus.Waiting, Priority = Priority.Normal, ContextId = 4, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 0, IsNextAction = false, WaitingFor = "Contractor site visit scheduled for Friday", WaitingStartedAt = baseDate.AddDays(-2), CreatedAt = baseDate.AddDays(-4) },

            // === COMPLETED (for reference) ===
            new() { Id = 8226, Title = "Setup CI/CD pipeline", Description = "Configure GitHub Actions for automated deployment", Status = ActionItemStatus.Completed, Priority = Priority.High, ProjectId = 8101, ContextId = 1, EnergyLevel = EnergyLevel.High, EstimatedMinutes = 180, IsNextAction = false, CompletedAt = baseDate.AddDays(-1), CreatedAt = baseDate.AddDays(-10) },
            new() { Id = 8227, Title = "Order office supplies", Description = "Paper, pens, sticky notes", Status = ActionItemStatus.Completed, Priority = Priority.Low, ContextId = 3, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 15, IsNextAction = false, CompletedAt = baseDate.AddDays(-2), CreatedAt = baseDate.AddDays(-5) },

            // === LONG TITLES (edge case testing) ===
            new() { Id = 8228, Title = "Meeting notes from yesterday", Description = "Action items from team standup", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = 1, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 15, IsNextAction = true, CreatedAt = baseDate.AddHours(-12) },
            new() { Id = 8229, Title = "Research and document the complete process for migrating our legacy authentication system to the new OAuth 2.0 provider", Description = "This is a complex task that requires understanding the current system, mapping user data, and ensuring backwards compatibility", Status = ActionItemStatus.Active, Priority = Priority.High, ProjectId = 8101, ContextId = 1, EnergyLevel = EnergyLevel.High, EstimatedMinutes = 480, IsNextAction = false, Deadline = baseDate.AddDays(14), CreatedAt = baseDate.AddDays(-3) },

            // === NO DESCRIPTION (minimal cards) ===
            new() { Id = 8230, Title = "Quick task", Status = ActionItemStatus.Active, Priority = Priority.Low, ContextId = 1, IsNextAction = true, CreatedAt = baseDate.AddHours(-2) },
            new() { Id = 8231, Title = "Another quick one", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = 3, IsNextAction = true, CreatedAt = baseDate.AddHours(-1) },
        };

        context.ActionItems.AddRange(actions);
    }
}
