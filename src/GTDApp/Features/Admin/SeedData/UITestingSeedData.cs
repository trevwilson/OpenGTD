using GTDApp.Features.Actions;
using GTDApp.Features.Inbox;
using GTDApp.Features.Projects;
using GTDApp.Features.Reference;
using GTDApp.Features.SomedayMaybe;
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

        // ===== SOMEDAY/MAYBE ITEMS - Various categories and review dates =====
        var somedayMaybeItems = new List<SomedayMaybeItem>
        {
            // Travel - mix of review dates
            new() { Id = 8301, Title = "Visit Japan", Description = "Cherry blossom season trip - spring would be ideal", Category = "Travel", ReviewDate = baseDate.AddDays(-7), CreatedAt = baseDate.AddDays(-60) }, // Past - due for review
            new() { Id = 8302, Title = "Road trip to national parks", Description = "Visit Yellowstone, Grand Canyon, Zion", Category = "Travel", ReviewDate = baseDate.AddDays(30), CreatedAt = baseDate.AddDays(-45) },
            new() { Id = 8303, Title = "Learn to scuba dive", Description = "Get PADI certification for tropical vacations", Category = "Travel", CreatedAt = baseDate.AddDays(-30) }, // No review date

            // Learning - various states
            new() { Id = 8304, Title = "Learn piano", Description = "Always wanted to play classical pieces", Category = "Learning", ReviewDate = baseDate.AddDays(-14), CreatedAt = baseDate.AddDays(-90) }, // Past - due for review
            new() { Id = 8305, Title = "Take photography course", Description = "Improve composition and lighting skills", Category = "Learning", ReviewDate = baseDate.AddDays(60), CreatedAt = baseDate.AddDays(-20) },
            new() { Id = 8306, Title = "Read 'Thinking, Fast and Slow'", Description = "Been on my reading list forever", Category = "Learning", CreatedAt = baseDate.AddDays(-100) },
            new() { Id = 8307, Title = "Learn Rust programming", Description = "Systems programming for performance-critical apps", Category = "Learning", ReviewDate = baseDate.AddDays(14), CreatedAt = baseDate.AddDays(-15) },

            // Home Improvement
            new() { Id = 8308, Title = "Build backyard deck", Description = "Outdoor entertaining space, maybe with a pergola", Category = "Home Improvement", ReviewDate = baseDate.AddDays(-3), CreatedAt = baseDate.AddDays(-120) }, // Past - due for review
            new() { Id = 8309, Title = "Convert garage to home gym", Description = "Need rubber flooring, rack, weights", Category = "Home Improvement", ReviewDate = baseDate.AddDays(90), CreatedAt = baseDate.AddDays(-30) },
            new() { Id = 8310, Title = "Install smart home system", Description = "Lights, thermostat, security cameras", Category = "Home Improvement", CreatedAt = baseDate.AddDays(-50) },

            // Career/Professional
            new() { Id = 8311, Title = "Get AWS certification", Description = "Solutions Architect Associate level", Category = "Career", ReviewDate = baseDate.AddDays(-21), CreatedAt = baseDate.AddDays(-180) }, // Past - due for review
            new() { Id = 8312, Title = "Start a tech blog", Description = "Share learnings and build personal brand", Category = "Career", ReviewDate = baseDate.AddDays(45), CreatedAt = baseDate.AddDays(-40) },
            new() { Id = 8313, Title = "Attend a tech conference", Description = "NDC, .NET Conf, or similar", Category = "Career", CreatedAt = baseDate.AddDays(-25) },

            // Health/Fitness
            new() { Id = 8314, Title = "Train for a marathon", Description = "26.2 miles - start with half marathon first", Category = "Health", ReviewDate = baseDate.AddDays(120), CreatedAt = baseDate.AddDays(-60) },
            new() { Id = 8315, Title = "Try rock climbing", Description = "Indoor bouldering gym nearby", Category = "Health", CreatedAt = baseDate.AddDays(-10) },

            // Hobbies/Creative
            new() { Id = 8316, Title = "Build a custom mechanical keyboard", Description = "Cherry MX switches, custom keycaps", Category = "Hobbies", ReviewDate = baseDate.AddDays(-1), CreatedAt = baseDate.AddDays(-35) }, // Past - due for review
            new() { Id = 8317, Title = "Learn woodworking", Description = "Start with small projects like cutting boards", Category = "Hobbies", ReviewDate = baseDate.AddDays(180), CreatedAt = baseDate.AddDays(-80) },
            new() { Id = 8318, Title = "Restore vintage car", Description = "Always wanted a classic Mustang", Category = "Hobbies", CreatedAt = baseDate.AddDays(-200) },

            // Financial
            new() { Id = 8319, Title = "Research real estate investing", Description = "Rental properties vs REITs", Category = "Financial", ReviewDate = baseDate.AddDays(30), CreatedAt = baseDate.AddDays(-45) },
            new() { Id = 8320, Title = "Create passive income streams", Description = "Dividends, digital products, etc.", Category = "Financial", CreatedAt = baseDate.AddDays(-90) },

            // No category (edge cases)
            new() { Id = 8321, Title = "Vague idea to explore later", Description = "Not sure what category this belongs to", CreatedAt = baseDate.AddDays(-5) },
            new() { Id = 8322, Title = "Something interesting I heard about", CreatedAt = baseDate.AddDays(-2) }, // No description either
        };

        context.SomedayMaybeItems.AddRange(somedayMaybeItems);

        // ===== TAGS for Reference Items =====
        var tags = new List<Tag>
        {
            new() { Id = 8401, Name = "Work", Description = "Work-related reference materials" },
            new() { Id = 8402, Name = "Personal", Description = "Personal reference materials" },
            new() { Id = 8403, Name = "Finance", Description = "Financial documents and resources" },
            new() { Id = 8404, Name = "Health", Description = "Health and medical information" },
            new() { Id = 8405, Name = "Tech", Description = "Technical documentation and resources" },
            new() { Id = 8406, Name = "Legal", Description = "Legal documents and contracts" },
            new() { Id = 8407, Name = "Travel", Description = "Travel documents and guides" },
            new() { Id = 8408, Name = "Recipes", Description = "Cooking recipes and meal ideas" },
            new() { Id = 8409, Name = "Home", Description = "Home maintenance and improvement" },
            new() { Id = 8410, Name = "Archived", Description = "Old items kept for reference" },
        };

        context.Tags.AddRange(tags);

        // ===== REFERENCE ITEMS - Various types with tags =====
        var referenceItems = new List<ReferenceItem>
        {
            // Documents/Files
            new() { Id = 8501, Title = "Home Insurance Policy 2024", Description = "Annual policy document - expires Dec 2024", FilePath = "/documents/insurance/home-policy-2024.pdf", CreatedAt = baseDate.AddDays(-90) },
            new() { Id = 8502, Title = "Employment Contract", Description = "Current employment agreement", FilePath = "/documents/work/employment-contract.pdf", CreatedAt = baseDate.AddDays(-365) },
            new() { Id = 8503, Title = "Mortgage Documents", Description = "Original mortgage paperwork and amendments", FilePath = "/documents/finance/mortgage/", CreatedAt = baseDate.AddDays(-730) },
            new() { Id = 8504, Title = "Car Title", Description = "Vehicle registration and title", FilePath = "/documents/auto/car-title.pdf", CreatedAt = baseDate.AddDays(-400) },

            // Links/URLs
            new() { Id = 8505, Title = "Blazor Documentation", Description = "Official Microsoft Blazor docs - bookmarked for reference", FilePath = "https://learn.microsoft.com/aspnet/core/blazor", CreatedAt = baseDate.AddDays(-30) },
            new() { Id = 8506, Title = "GTD Methodology Guide", Description = "David Allen's Getting Things Done overview", FilePath = "https://gettingthingsdone.com/what-is-gtd/", CreatedAt = baseDate.AddDays(-180) },
            new() { Id = 8507, Title = "401k Provider Login", Description = "Retirement account portal", FilePath = "https://www.fidelity.com/", CreatedAt = baseDate.AddDays(-200) },
            new() { Id = 8508, Title = "Health Insurance Portal", Description = "Claims and benefits", FilePath = "https://www.anthem.com/", CreatedAt = baseDate.AddDays(-150) },

            // Notes/Text reference
            new() { Id = 8509, Title = "WiFi Passwords", Description = "Home: MyNetwork123\nGuest: Welcome2024\nOffice: WorkNet456", CreatedAt = baseDate.AddDays(-60) },
            new() { Id = 8510, Title = "Emergency Contacts", Description = "Doctor: 555-1234\nPlumber: 555-5678\nElectrician: 555-9012", CreatedAt = baseDate.AddDays(-120) },
            new() { Id = 8511, Title = "Software License Keys", Description = "Various software licenses for reference", FilePath = "/documents/software/licenses.txt", CreatedAt = baseDate.AddDays(-45) },

            // Recipes
            new() { Id = 8512, Title = "Grandma's Lasagna Recipe", Description = "Secret family recipe - use fresh basil!", CreatedAt = baseDate.AddDays(-500) },
            new() { Id = 8513, Title = "Sourdough Bread Guide", Description = "Detailed instructions for perfect sourdough", FilePath = "https://www.kingarthurflour.com/recipes/sourdough", CreatedAt = baseDate.AddDays(-80) },

            // Travel info
            new() { Id = 8514, Title = "Passport Information", Description = "Passport #: ABC123456, Expires: 2028-05-15", CreatedAt = baseDate.AddDays(-300) },
            new() { Id = 8515, Title = "Frequent Flyer Numbers", Description = "Delta: 1234567890\nUnited: 0987654321\nAmerican: 1122334455", CreatedAt = baseDate.AddDays(-250) },

            // Home maintenance
            new() { Id = 8516, Title = "HVAC Filter Size", Description = "20x25x1 - replace every 3 months", CreatedAt = baseDate.AddDays(-100) },
            new() { Id = 8517, Title = "Paint Colors Used", Description = "Living room: Sherwin Williams SW7015 Repose Gray\nBedroom: Benjamin Moore OC-17 White Dove", CreatedAt = baseDate.AddDays(-400) },
            new() { Id = 8518, Title = "Appliance Manuals", Description = "Collection of PDF manuals for home appliances", FilePath = "/documents/home/manuals/", CreatedAt = baseDate.AddDays(-350) },

            // Tech references
            new() { Id = 8519, Title = "Server Configuration Notes", Description = "Production server setup and config details", FilePath = "/documents/work/server-config.md", CreatedAt = baseDate.AddDays(-20) },
            new() { Id = 8520, Title = "API Keys Reference", Description = "Development API keys (non-production)", FilePath = "/documents/dev/api-keys.enc", CreatedAt = baseDate.AddDays(-15) },

            // No file path (just notes)
            new() { Id = 8521, Title = "Meeting Notes - Project Kickoff", Description = "Key decisions from Jan 15 kickoff meeting:\n- Timeline: 3 months\n- Budget: $50k\n- Lead: Sarah", CreatedAt = baseDate.AddDays(-10) },
            new() { Id = 8522, Title = "Book Recommendations", Description = "To read: Atomic Habits, Deep Work, The Pragmatic Programmer", CreatedAt = baseDate.AddDays(-5) },
        };

        context.ReferenceItems.AddRange(referenceItems);

        // ===== REFERENCE TAGS (many-to-many relationships) =====
        var referenceTags = new List<ReferenceTag>
        {
            // Home Insurance - Personal, Finance, Legal
            new() { ReferenceItemId = 8501, TagId = 8402 },
            new() { ReferenceItemId = 8501, TagId = 8403 },
            new() { ReferenceItemId = 8501, TagId = 8406 },

            // Employment Contract - Work, Legal
            new() { ReferenceItemId = 8502, TagId = 8401 },
            new() { ReferenceItemId = 8502, TagId = 8406 },

            // Mortgage - Finance, Legal, Home
            new() { ReferenceItemId = 8503, TagId = 8403 },
            new() { ReferenceItemId = 8503, TagId = 8406 },
            new() { ReferenceItemId = 8503, TagId = 8409 },

            // Car Title - Personal, Legal
            new() { ReferenceItemId = 8504, TagId = 8402 },
            new() { ReferenceItemId = 8504, TagId = 8406 },

            // Blazor Docs - Tech, Work
            new() { ReferenceItemId = 8505, TagId = 8405 },
            new() { ReferenceItemId = 8505, TagId = 8401 },

            // GTD Guide - Personal, Work
            new() { ReferenceItemId = 8506, TagId = 8402 },
            new() { ReferenceItemId = 8506, TagId = 8401 },

            // 401k - Finance
            new() { ReferenceItemId = 8507, TagId = 8403 },

            // Health Insurance - Health, Finance
            new() { ReferenceItemId = 8508, TagId = 8404 },
            new() { ReferenceItemId = 8508, TagId = 8403 },

            // WiFi Passwords - Home, Tech
            new() { ReferenceItemId = 8509, TagId = 8409 },
            new() { ReferenceItemId = 8509, TagId = 8405 },

            // Emergency Contacts - Personal, Health, Home
            new() { ReferenceItemId = 8510, TagId = 8402 },
            new() { ReferenceItemId = 8510, TagId = 8404 },
            new() { ReferenceItemId = 8510, TagId = 8409 },

            // Software Licenses - Tech, Work
            new() { ReferenceItemId = 8511, TagId = 8405 },
            new() { ReferenceItemId = 8511, TagId = 8401 },

            // Recipes - Recipes tag only
            new() { ReferenceItemId = 8512, TagId = 8408 },
            new() { ReferenceItemId = 8513, TagId = 8408 },

            // Travel info - Travel, Personal
            new() { ReferenceItemId = 8514, TagId = 8407 },
            new() { ReferenceItemId = 8514, TagId = 8402 },
            new() { ReferenceItemId = 8515, TagId = 8407 },

            // Home maintenance - Home
            new() { ReferenceItemId = 8516, TagId = 8409 },
            new() { ReferenceItemId = 8517, TagId = 8409 },
            new() { ReferenceItemId = 8518, TagId = 8409 },

            // Tech references - Tech, Work
            new() { ReferenceItemId = 8519, TagId = 8405 },
            new() { ReferenceItemId = 8519, TagId = 8401 },
            new() { ReferenceItemId = 8520, TagId = 8405 },
            new() { ReferenceItemId = 8520, TagId = 8401 },

            // Meeting notes - Work
            new() { ReferenceItemId = 8521, TagId = 8401 },

            // Book recommendations - Personal
            new() { ReferenceItemId = 8522, TagId = 8402 },
        };

        context.ReferenceTags.AddRange(referenceTags);
    }
}
