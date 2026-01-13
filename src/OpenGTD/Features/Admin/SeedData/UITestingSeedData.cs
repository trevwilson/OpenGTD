using OpenGTD.Features.Actions;
using OpenGTD.Features.Inbox;
using OpenGTD.Features.Projects;
using OpenGTD.Features.Reference;
using OpenGTD.Features.SomedayMaybe;
using OpenGTD.Shared;
using OpenGTD.Shared.Persistence;

namespace OpenGTD.Features.Admin.SeedData;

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
    // Context GUIDs (from ContextConfiguration)
    private static readonly Guid ContextComputer = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid ContextPhone = Guid.Parse("10000000-0000-0000-0000-000000000002");
    private static readonly Guid ContextErrands = Guid.Parse("10000000-0000-0000-0000-000000000003");
    private static readonly Guid ContextHome = Guid.Parse("10000000-0000-0000-0000-000000000004");
    private static readonly Guid ContextOffice = Guid.Parse("10000000-0000-0000-0000-000000000005");

    // Inbox Item GUIDs (20000000-0000-0000-0001-XXXXXXXXXXXX)
    private static readonly Guid Inbox001 = Guid.Parse("20000000-0000-0000-0001-000000000001");
    private static readonly Guid Inbox002 = Guid.Parse("20000000-0000-0000-0001-000000000002");
    private static readonly Guid Inbox003 = Guid.Parse("20000000-0000-0000-0001-000000000003");
    private static readonly Guid Inbox004 = Guid.Parse("20000000-0000-0000-0001-000000000004");
    private static readonly Guid Inbox005 = Guid.Parse("20000000-0000-0000-0001-000000000005");
    private static readonly Guid Inbox006 = Guid.Parse("20000000-0000-0000-0001-000000000006");
    private static readonly Guid Inbox007 = Guid.Parse("20000000-0000-0000-0001-000000000007");
    private static readonly Guid Inbox008 = Guid.Parse("20000000-0000-0000-0001-000000000008");
    private static readonly Guid Inbox009 = Guid.Parse("20000000-0000-0000-0001-000000000009");
    private static readonly Guid Inbox010 = Guid.Parse("20000000-0000-0000-0001-000000000010");
    private static readonly Guid Inbox011 = Guid.Parse("20000000-0000-0000-0001-000000000011");
    private static readonly Guid Inbox012 = Guid.Parse("20000000-0000-0000-0001-000000000012");
    private static readonly Guid Inbox013 = Guid.Parse("20000000-0000-0000-0001-000000000013");
    private static readonly Guid Inbox014 = Guid.Parse("20000000-0000-0000-0001-000000000014");
    private static readonly Guid Inbox015 = Guid.Parse("20000000-0000-0000-0001-000000000015");
    private static readonly Guid Inbox016 = Guid.Parse("20000000-0000-0000-0001-000000000016");
    private static readonly Guid Inbox017 = Guid.Parse("20000000-0000-0000-0001-000000000017");
    private static readonly Guid Inbox018 = Guid.Parse("20000000-0000-0000-0001-000000000018");
    private static readonly Guid Inbox019 = Guid.Parse("20000000-0000-0000-0001-000000000019");
    private static readonly Guid Inbox020 = Guid.Parse("20000000-0000-0000-0001-000000000020");
    private static readonly Guid Inbox021 = Guid.Parse("20000000-0000-0000-0001-000000000021");
    private static readonly Guid Inbox022 = Guid.Parse("20000000-0000-0000-0001-000000000022");
    private static readonly Guid Inbox023 = Guid.Parse("20000000-0000-0000-0001-000000000023");
    private static readonly Guid Inbox024 = Guid.Parse("20000000-0000-0000-0001-000000000024");
    private static readonly Guid Inbox025 = Guid.Parse("20000000-0000-0000-0001-000000000025");
    private static readonly Guid Inbox026 = Guid.Parse("20000000-0000-0000-0001-000000000026");
    private static readonly Guid Inbox027 = Guid.Parse("20000000-0000-0000-0001-000000000027");
    private static readonly Guid Inbox028 = Guid.Parse("20000000-0000-0000-0001-000000000028");
    private static readonly Guid Inbox029 = Guid.Parse("20000000-0000-0000-0001-000000000029");
    private static readonly Guid Inbox030 = Guid.Parse("20000000-0000-0000-0001-000000000030");
    private static readonly Guid Inbox031 = Guid.Parse("20000000-0000-0000-0001-000000000031");
    private static readonly Guid Inbox032 = Guid.Parse("20000000-0000-0000-0001-000000000032");
    private static readonly Guid Inbox033 = Guid.Parse("20000000-0000-0000-0001-000000000033");
    private static readonly Guid Inbox034 = Guid.Parse("20000000-0000-0000-0001-000000000034");
    private static readonly Guid Inbox035 = Guid.Parse("20000000-0000-0000-0001-000000000035");
    private static readonly Guid Inbox036 = Guid.Parse("20000000-0000-0000-0001-000000000036");
    private static readonly Guid Inbox037 = Guid.Parse("20000000-0000-0000-0001-000000000037");
    private static readonly Guid Inbox038 = Guid.Parse("20000000-0000-0000-0001-000000000038");
    private static readonly Guid Inbox039 = Guid.Parse("20000000-0000-0000-0001-000000000039");
    private static readonly Guid Inbox040 = Guid.Parse("20000000-0000-0000-0001-000000000040");

    // Project GUIDs (20000000-0000-0000-0002-XXXXXXXXXXXX)
    private static readonly Guid Project001 = Guid.Parse("20000000-0000-0000-0002-000000000001");
    private static readonly Guid Project002 = Guid.Parse("20000000-0000-0000-0002-000000000002");
    private static readonly Guid Project003 = Guid.Parse("20000000-0000-0000-0002-000000000003");
    private static readonly Guid Project004 = Guid.Parse("20000000-0000-0000-0002-000000000004");
    private static readonly Guid Project005 = Guid.Parse("20000000-0000-0000-0002-000000000005");
    private static readonly Guid Project006 = Guid.Parse("20000000-0000-0000-0002-000000000006");

    // Action Item GUIDs (20000000-0000-0000-0003-XXXXXXXXXXXX)
    private static readonly Guid Action001 = Guid.Parse("20000000-0000-0000-0003-000000000001");
    private static readonly Guid Action002 = Guid.Parse("20000000-0000-0000-0003-000000000002");
    private static readonly Guid Action003 = Guid.Parse("20000000-0000-0000-0003-000000000003");
    private static readonly Guid Action004 = Guid.Parse("20000000-0000-0000-0003-000000000004");
    private static readonly Guid Action005 = Guid.Parse("20000000-0000-0000-0003-000000000005");
    private static readonly Guid Action006 = Guid.Parse("20000000-0000-0000-0003-000000000006");
    private static readonly Guid Action007 = Guid.Parse("20000000-0000-0000-0003-000000000007");
    private static readonly Guid Action008 = Guid.Parse("20000000-0000-0000-0003-000000000008");
    private static readonly Guid Action009 = Guid.Parse("20000000-0000-0000-0003-000000000009");
    private static readonly Guid Action010 = Guid.Parse("20000000-0000-0000-0003-000000000010");
    private static readonly Guid Action011 = Guid.Parse("20000000-0000-0000-0003-000000000011");
    private static readonly Guid Action012 = Guid.Parse("20000000-0000-0000-0003-000000000012");
    private static readonly Guid Action013 = Guid.Parse("20000000-0000-0000-0003-000000000013");
    private static readonly Guid Action014 = Guid.Parse("20000000-0000-0000-0003-000000000014");
    private static readonly Guid Action015 = Guid.Parse("20000000-0000-0000-0003-000000000015");
    private static readonly Guid Action016 = Guid.Parse("20000000-0000-0000-0003-000000000016");
    private static readonly Guid Action017 = Guid.Parse("20000000-0000-0000-0003-000000000017");
    private static readonly Guid Action018 = Guid.Parse("20000000-0000-0000-0003-000000000018");
    private static readonly Guid Action019 = Guid.Parse("20000000-0000-0000-0003-000000000019");
    private static readonly Guid Action020 = Guid.Parse("20000000-0000-0000-0003-000000000020");
    private static readonly Guid Action021 = Guid.Parse("20000000-0000-0000-0003-000000000021");
    private static readonly Guid Action022 = Guid.Parse("20000000-0000-0000-0003-000000000022");
    private static readonly Guid Action023 = Guid.Parse("20000000-0000-0000-0003-000000000023");
    private static readonly Guid Action024 = Guid.Parse("20000000-0000-0000-0003-000000000024");
    private static readonly Guid Action025 = Guid.Parse("20000000-0000-0000-0003-000000000025");
    private static readonly Guid Action026 = Guid.Parse("20000000-0000-0000-0003-000000000026");
    private static readonly Guid Action027 = Guid.Parse("20000000-0000-0000-0003-000000000027");
    private static readonly Guid Action028 = Guid.Parse("20000000-0000-0000-0003-000000000028");
    private static readonly Guid Action029 = Guid.Parse("20000000-0000-0000-0003-000000000029");
    private static readonly Guid Action030 = Guid.Parse("20000000-0000-0000-0003-000000000030");
    private static readonly Guid Action031 = Guid.Parse("20000000-0000-0000-0003-000000000031");

    // Someday/Maybe GUIDs (20000000-0000-0000-0004-XXXXXXXXXXXX)
    private static readonly Guid Someday001 = Guid.Parse("20000000-0000-0000-0004-000000000001");
    private static readonly Guid Someday002 = Guid.Parse("20000000-0000-0000-0004-000000000002");
    private static readonly Guid Someday003 = Guid.Parse("20000000-0000-0000-0004-000000000003");
    private static readonly Guid Someday004 = Guid.Parse("20000000-0000-0000-0004-000000000004");
    private static readonly Guid Someday005 = Guid.Parse("20000000-0000-0000-0004-000000000005");
    private static readonly Guid Someday006 = Guid.Parse("20000000-0000-0000-0004-000000000006");
    private static readonly Guid Someday007 = Guid.Parse("20000000-0000-0000-0004-000000000007");
    private static readonly Guid Someday008 = Guid.Parse("20000000-0000-0000-0004-000000000008");
    private static readonly Guid Someday009 = Guid.Parse("20000000-0000-0000-0004-000000000009");
    private static readonly Guid Someday010 = Guid.Parse("20000000-0000-0000-0004-000000000010");
    private static readonly Guid Someday011 = Guid.Parse("20000000-0000-0000-0004-000000000011");
    private static readonly Guid Someday012 = Guid.Parse("20000000-0000-0000-0004-000000000012");
    private static readonly Guid Someday013 = Guid.Parse("20000000-0000-0000-0004-000000000013");
    private static readonly Guid Someday014 = Guid.Parse("20000000-0000-0000-0004-000000000014");
    private static readonly Guid Someday015 = Guid.Parse("20000000-0000-0000-0004-000000000015");
    private static readonly Guid Someday016 = Guid.Parse("20000000-0000-0000-0004-000000000016");
    private static readonly Guid Someday017 = Guid.Parse("20000000-0000-0000-0004-000000000017");
    private static readonly Guid Someday018 = Guid.Parse("20000000-0000-0000-0004-000000000018");
    private static readonly Guid Someday019 = Guid.Parse("20000000-0000-0000-0004-000000000019");
    private static readonly Guid Someday020 = Guid.Parse("20000000-0000-0000-0004-000000000020");
    private static readonly Guid Someday021 = Guid.Parse("20000000-0000-0000-0004-000000000021");
    private static readonly Guid Someday022 = Guid.Parse("20000000-0000-0000-0004-000000000022");

    // Tag GUIDs (20000000-0000-0000-0005-XXXXXXXXXXXX)
    private static readonly Guid Tag001 = Guid.Parse("20000000-0000-0000-0005-000000000001");
    private static readonly Guid Tag002 = Guid.Parse("20000000-0000-0000-0005-000000000002");
    private static readonly Guid Tag003 = Guid.Parse("20000000-0000-0000-0005-000000000003");
    private static readonly Guid Tag004 = Guid.Parse("20000000-0000-0000-0005-000000000004");
    private static readonly Guid Tag005 = Guid.Parse("20000000-0000-0000-0005-000000000005");
    private static readonly Guid Tag006 = Guid.Parse("20000000-0000-0000-0005-000000000006");
    private static readonly Guid Tag007 = Guid.Parse("20000000-0000-0000-0005-000000000007");
    private static readonly Guid Tag008 = Guid.Parse("20000000-0000-0000-0005-000000000008");
    private static readonly Guid Tag009 = Guid.Parse("20000000-0000-0000-0005-000000000009");
    private static readonly Guid Tag010 = Guid.Parse("20000000-0000-0000-0005-000000000010");

    // Reference Item GUIDs (20000000-0000-0000-0006-XXXXXXXXXXXX)
    private static readonly Guid Reference001 = Guid.Parse("20000000-0000-0000-0006-000000000001");
    private static readonly Guid Reference002 = Guid.Parse("20000000-0000-0000-0006-000000000002");
    private static readonly Guid Reference003 = Guid.Parse("20000000-0000-0000-0006-000000000003");
    private static readonly Guid Reference004 = Guid.Parse("20000000-0000-0000-0006-000000000004");
    private static readonly Guid Reference005 = Guid.Parse("20000000-0000-0000-0006-000000000005");
    private static readonly Guid Reference006 = Guid.Parse("20000000-0000-0000-0006-000000000006");
    private static readonly Guid Reference007 = Guid.Parse("20000000-0000-0000-0006-000000000007");
    private static readonly Guid Reference008 = Guid.Parse("20000000-0000-0000-0006-000000000008");
    private static readonly Guid Reference009 = Guid.Parse("20000000-0000-0000-0006-000000000009");
    private static readonly Guid Reference010 = Guid.Parse("20000000-0000-0000-0006-000000000010");
    private static readonly Guid Reference011 = Guid.Parse("20000000-0000-0000-0006-000000000011");
    private static readonly Guid Reference012 = Guid.Parse("20000000-0000-0000-0006-000000000012");
    private static readonly Guid Reference013 = Guid.Parse("20000000-0000-0000-0006-000000000013");
    private static readonly Guid Reference014 = Guid.Parse("20000000-0000-0000-0006-000000000014");
    private static readonly Guid Reference015 = Guid.Parse("20000000-0000-0000-0006-000000000015");
    private static readonly Guid Reference016 = Guid.Parse("20000000-0000-0000-0006-000000000016");
    private static readonly Guid Reference017 = Guid.Parse("20000000-0000-0000-0006-000000000017");
    private static readonly Guid Reference018 = Guid.Parse("20000000-0000-0000-0006-000000000018");
    private static readonly Guid Reference019 = Guid.Parse("20000000-0000-0000-0006-000000000019");
    private static readonly Guid Reference020 = Guid.Parse("20000000-0000-0000-0006-000000000020");
    private static readonly Guid Reference021 = Guid.Parse("20000000-0000-0000-0006-000000000021");
    private static readonly Guid Reference022 = Guid.Parse("20000000-0000-0000-0006-000000000022");

    public static void Seed(GTDDbContext context)
    {
        var now = DateTime.UtcNow;
        var baseDate = new DateTime(now.Year, now.Month, now.Day, 0, 0, 0, DateTimeKind.Utc);

        // ===== INBOX ITEMS - Various types and lengths =====
        var inboxItems = new List<InboxItem>
        {
            // Short titles
            new() { Id = Inbox001, Title = "Call mom", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-1) },
            new() { Id = Inbox002, Title = "Buy milk", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-2) },
            new() { Id = Inbox003, Title = "Fix bug", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-3) },

            // Medium titles with descriptions
            new() { Id = Inbox004, Title = "Review pull request from Sarah", Description = "PR #234 for the auth refactor", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-4) },
            new() { Id = Inbox005, Title = "Book flight for conference", Description = "DevConf 2025 in Seattle, March 15-17", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-5) },

            // Long titles
            new() { Id = Inbox006, Title = "Research best practices for implementing real-time notifications in Blazor Server applications", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-6) },
            new() { Id = Inbox007, Title = "Schedule meeting with marketing team to discuss Q2 campaign strategy and budget allocation", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-7) },

            // Different types
            new() { Id = Inbox008, Title = "https://github.com/dotnet/aspnetcore/issues/12345", Description = "Interesting Blazor issue to track", Type = InboxItemType.Link, SourcePath = "https://github.com/dotnet/aspnetcore/issues/12345", CapturedAt = baseDate.AddHours(-8) },
            new() { Id = Inbox009, Title = "project-specs.pdf", Description = "New project requirements from client", Type = InboxItemType.FileReference, SourcePath = "/downloads/project-specs.pdf", CapturedAt = baseDate.AddHours(-9) },
            new() { Id = Inbox010, Title = "screenshot-2024-01-15.png", Type = InboxItemType.FileReference, SourcePath = "/screenshots/screenshot-2024-01-15.png", CapturedAt = baseDate.AddHours(-10) },

            // Many more for inbox stress testing
            new() { Id = Inbox011, Title = "Dentist appointment reminder", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-11) },
            new() { Id = Inbox012, Title = "Renew car registration", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-12) },
            new() { Id = Inbox013, Title = "Order birthday gift for Alex", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-13) },
            new() { Id = Inbox014, Title = "Review insurance policy", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-14) },
            new() { Id = Inbox015, Title = "Update LinkedIn profile", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-15) },
            new() { Id = Inbox016, Title = "Clean out garage", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-16) },
            new() { Id = Inbox017, Title = "Research new laptop options", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-17) },
            new() { Id = Inbox018, Title = "Set up automatic bill pay", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-18) },
            new() { Id = Inbox019, Title = "Plan weekend hiking trip", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-19) },
            new() { Id = Inbox020, Title = "Cancel unused subscriptions", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-20) },
            new() { Id = Inbox021, Title = "Back up photos to cloud", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-21) },
            new() { Id = Inbox022, Title = "Schedule HVAC maintenance", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-22) },
            new() { Id = Inbox023, Title = "Organize digital files", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-23) },
            new() { Id = Inbox024, Title = "Research meal prep services", Type = InboxItemType.Note, CapturedAt = baseDate.AddHours(-24) },
            new() { Id = Inbox025, Title = "Update emergency contacts", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-2) },
            new() { Id = Inbox026, Title = "Review credit card rewards", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-2).AddHours(-1) },
            new() { Id = Inbox027, Title = "Plan team building activity", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-2).AddHours(-2) },
            new() { Id = Inbox028, Title = "Fix leaky faucet", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-3) },
            new() { Id = Inbox029, Title = "Learn keyboard shortcuts", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-3).AddHours(-5) },
            new() { Id = Inbox030, Title = "Create budget spreadsheet", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-4) },
            new() { Id = Inbox031, Title = "Research home security systems", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-5) },
            new() { Id = Inbox032, Title = "Sort through old emails", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-6) },
            new() { Id = Inbox033, Title = "Update address book", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-7) },
            new() { Id = Inbox034, Title = "Plan garden layout", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-8) },
            new() { Id = Inbox035, Title = "Research standing desk options", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-9) },
            new() { Id = Inbox036, Title = "Schedule annual physical", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-10) },
            new() { Id = Inbox037, Title = "Organize tax documents", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-11) },
            new() { Id = Inbox038, Title = "Research new recipes", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-12) },
            new() { Id = Inbox039, Title = "Update resume", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-13) },
            new() { Id = Inbox040, Title = "Clean out closet", Type = InboxItemType.Note, CapturedAt = baseDate.AddDays(-14) },
        };

        context.InboxItems.AddRange(inboxItems);

        // ===== PROJECTS - Different statuses =====
        var projects = new List<Project>
        {
            new() { Id = Project001, Title = "Website Redesign", Description = "Complete overhaul of company website", Status = ProjectStatus.Active, Priority = Priority.High, Deadline = baseDate.AddDays(30), CreatedAt = baseDate.AddDays(-20) },
            new() { Id = Project002, Title = "Home Office Organization", Description = "Clean and organize home office space", Status = ProjectStatus.Active, Priority = Priority.Normal, CreatedAt = baseDate.AddDays(-15) },
            new() { Id = Project003, Title = "Learn Spanish", Description = "Become conversational in Spanish", Status = ProjectStatus.Active, Priority = Priority.Low, CreatedAt = baseDate.AddDays(-60) },
            new() { Id = Project004, Title = "Q1 Marketing Campaign", Description = "Plan and execute Q1 marketing", Status = ProjectStatus.Active, Priority = Priority.High, Deadline = baseDate.AddDays(45), CreatedAt = baseDate.AddDays(-10) },
            new() { Id = Project005, Title = "Kitchen Renovation", Description = "Major kitchen remodel", Status = ProjectStatus.OnHold, Priority = Priority.Normal, CreatedAt = baseDate.AddDays(-90) },
            new() { Id = Project006, Title = "Annual Report", Description = "Complete annual company report", Status = ProjectStatus.Completed, Priority = Priority.High, CompletedAt = baseDate.AddDays(-5), CreatedAt = baseDate.AddDays(-40) },
        };

        context.Projects.AddRange(projects);

        // ===== ACTION ITEMS - Maximum variety =====
        var actions = new List<ActionItem>
        {
            // === HIGH PRIORITY with various deadlines ===
            // Overdue
            new() { Id = Action001, Title = "Submit expense report", Description = "Q4 expenses need to be submitted ASAP", Status = ActionItemStatus.Active, Priority = Priority.High, ContextId = ContextComputer, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 30, IsNextAction = true, Deadline = baseDate.AddDays(-2), CreatedAt = baseDate.AddDays(-10) },
            // Due today
            new() { Id = Action002, Title = "Prepare presentation slides", Description = "Board meeting presentation for tomorrow", Status = ActionItemStatus.Active, Priority = Priority.High, ContextId = ContextComputer, EnergyLevel = EnergyLevel.High, EstimatedMinutes = 120, IsNextAction = true, Deadline = baseDate, CreatedAt = baseDate.AddDays(-3) },
            // Due this week
            new() { Id = Action003, Title = "Create design mockups", Description = "Design new homepage and key pages in Figma www.github.com", Status = ActionItemStatus.Active, Priority = Priority.High, ProjectId = Project001, ContextId = ContextComputer, EnergyLevel = EnergyLevel.High, EstimatedMinutes = 240, IsNextAction = true, Deadline = baseDate.AddDays(3), CreatedAt = baseDate.AddDays(-5) },
            // Due next week
            new() { Id = Action004, Title = "Review contract terms", Description = "Legal review of vendor agreement", Status = ActionItemStatus.Active, Priority = Priority.High, ContextId = ContextComputer, EnergyLevel = EnergyLevel.Medium, EstimatedMinutes = 60, IsNextAction = true, Deadline = baseDate.AddDays(8), CreatedAt = baseDate.AddDays(-2) },
            // Due next month
            new() { Id = Action005, Title = "Complete security audit", Description = "Annual security review and documentation", Status = ActionItemStatus.Active, Priority = Priority.High, ContextId = ContextComputer, EnergyLevel = EnergyLevel.High, EstimatedMinutes = 480, IsNextAction = false, Deadline = baseDate.AddDays(25), CreatedAt = baseDate.AddDays(-1) },

            // === NORMAL PRIORITY - Various states ===
            new() { Id = Action006, Title = "Schedule dentist appointment", Description = "Call to book annual cleaning", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = ContextPhone, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 10, IsNextAction = true, CreatedAt = baseDate.AddDays(-2) },
            new() { Id = Action007, Title = "Buy groceries", Description = "Weekly grocery shopping", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = ContextErrands, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 45, IsNextAction = true, CreatedAt = baseDate.AddDays(-1) },
            new() { Id = Action008, Title = "Email to review", Description = "Response needed for client inquiry", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = ContextPhone, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 10, IsNextAction = true, CreatedAt = baseDate.AddHours(-5) },
            new() { Id = Action009, Title = "Email to review", Description = "Follow up on partnership proposal", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = ContextPhone, EnergyLevel = EnergyLevel.Medium, EstimatedMinutes = 15, IsNextAction = true, CreatedAt = baseDate.AddHours(-3) },
            new() { Id = Action010, Title = "Sort through desk drawers", Description = "Remove old papers and organize supplies", Status = ActionItemStatus.Active, Priority = Priority.Normal, ProjectId = Project002, ContextId = ContextHome, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 30, IsNextAction = false, CreatedAt = baseDate.AddDays(-7) },
            new() { Id = Action011, Title = "Buy desk organizer", Description = "Get a new organizer for pens and supplies", Status = ActionItemStatus.Active, Priority = Priority.Normal, ProjectId = Project002, ContextId = ContextErrands, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 15, IsNextAction = false, CreatedAt = baseDate.AddDays(-6) },

            // === LOW PRIORITY ===
            new() { Id = Action012, Title = "Complete Duolingo lesson", Description = "Daily Spanish practice - 15 minutes", Status = ActionItemStatus.Active, Priority = Priority.Low, ProjectId = Project003, ContextId = ContextComputer, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 15, IsNextAction = true, CreatedAt = baseDate.AddDays(-1) },
            new() { Id = Action013, Title = "Watch Spanish TV show", Description = "Watch one episode with Spanish subtitles", Status = ActionItemStatus.Active, Priority = Priority.Low, ProjectId = Project003, ContextId = ContextHome, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 45, IsNextAction = false, CreatedAt = baseDate.AddDays(-1) },
            new() { Id = Action014, Title = "Organize digital photos", Description = "Sort and tag photos from last vacation", Status = ActionItemStatus.Active, Priority = Priority.Low, ContextId = ContextComputer, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 60, IsNextAction = false, CreatedAt = baseDate.AddDays(-5) },
            new() { Id = Action015, Title = "Research standing desks", Description = "Compare options and prices for home office upgrade", Status = ActionItemStatus.Active, Priority = Priority.Low, ProjectId = Project002, ContextId = ContextComputer, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 30, IsNextAction = false, CreatedAt = baseDate.AddDays(-3) },

            // === VARIOUS CONTEXTS ===
            // @computer
            new() { Id = Action016, Title = "ffmpeg.dll", Description = "Go to http://www.github.com", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = ContextComputer, EnergyLevel = EnergyLevel.High, EstimatedMinutes = 90, IsNextAction = true, CreatedAt = baseDate.AddDays(-2) },
            // @phone
            new() { Id = Action017, Title = "Call insurance company", Description = "Inquire about policy changes", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = ContextPhone, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 20, IsNextAction = false, CreatedAt = baseDate.AddDays(-4) },
            // @errands
            new() { Id = Action018, Title = "Return Amazon package", Description = "Drop off at UPS store", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = ContextErrands, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 15, IsNextAction = true, CreatedAt = baseDate.AddDays(-1) },
            // @home
            new() { Id = Action019, Title = "Fix leaky faucet", Description = "Kitchen sink has been dripping", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = ContextHome, EnergyLevel = EnergyLevel.Medium, EstimatedMinutes = 45, IsNextAction = true, CreatedAt = baseDate.AddDays(-3) },
            // @office
            new() { Id = Action020, Title = "Team standup meeting", Description = "Daily sync with development team", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = ContextOffice, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 15, IsNextAction = true, CreatedAt = baseDate.AddDays(-1) },

            // === NO PROJECT, NO CONTEXT (edge cases) ===
            new() { Id = Action021, Title = "Random thought to process", Description = "Need to think about this more", Status = ActionItemStatus.Active, Priority = Priority.Low, EnergyLevel = EnergyLevel.Low, IsNextAction = false, CreatedAt = baseDate.AddDays(-1) },

            // === TASKS WITH START DATES (not yet available) ===
            new() { Id = Action022, Title = "Deploy to production", Description = "Release v2.0 to production servers - waiting for QA signoff", Status = ActionItemStatus.Active, Priority = Priority.High, ContextId = ContextComputer, EnergyLevel = EnergyLevel.High, EstimatedMinutes = 60, IsNextAction = false, StartDate = baseDate.AddDays(3), CreatedAt = baseDate.AddDays(-2) },
            new() { Id = Action023, Title = "Start kitchen renovation", Description = "Begin demolition work - permits pending", Status = ActionItemStatus.Active, Priority = Priority.Normal, ProjectId = Project005, ContextId = ContextHome, EnergyLevel = EnergyLevel.High, EstimatedMinutes = 480, IsNextAction = false, StartDate = baseDate.AddDays(14), CreatedAt = baseDate.AddDays(-30) },

            // === WAITING FOR ===
            new() { Id = Action024, Title = "Receive client feedback", Description = "Waiting for design approval", Status = ActionItemStatus.Waiting, Priority = Priority.High, ProjectId = Project001, ContextId = ContextComputer, EnergyLevel = EnergyLevel.Low, IsNextAction = false, WaitingFor = "Client review of mockups", WaitingStartedAt = baseDate.AddDays(-3), CreatedAt = baseDate.AddDays(-5) },
            new() { Id = Action025, Title = "Get quote from contractor", Description = "Bathroom tile replacement", Status = ActionItemStatus.Waiting, Priority = Priority.Normal, ContextId = ContextHome, EnergyLevel = EnergyLevel.Low, IsNextAction = false, WaitingFor = "Contractor site visit scheduled for Friday", WaitingStartedAt = baseDate.AddDays(-2), CreatedAt = baseDate.AddDays(-4) },

            // === COMPLETED (for reference) ===
            new() { Id = Action026, Title = "Setup CI/CD pipeline", Description = "Configure GitHub Actions for automated deployment", Status = ActionItemStatus.Completed, Priority = Priority.High, ProjectId = Project001, ContextId = ContextComputer, EnergyLevel = EnergyLevel.High, EstimatedMinutes = 180, IsNextAction = false, CompletedAt = baseDate.AddDays(-1), CreatedAt = baseDate.AddDays(-10) },
            new() { Id = Action027, Title = "Order office supplies", Description = "Paper, pens, sticky notes", Status = ActionItemStatus.Completed, Priority = Priority.Low, ContextId = ContextErrands, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 15, IsNextAction = false, CompletedAt = baseDate.AddDays(-2), CreatedAt = baseDate.AddDays(-5) },

            // === LONG TITLES (edge case testing) ===
            new() { Id = Action028, Title = "Meeting notes from yesterday", Description = "Action items from team standup", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = ContextComputer, EnergyLevel = EnergyLevel.Low, EstimatedMinutes = 15, IsNextAction = true, CreatedAt = baseDate.AddHours(-12) },
            new() { Id = Action029, Title = "Research and document the complete process for migrating our legacy authentication system to the new OAuth 2.0 provider", Description = "This is a complex task that requires understanding the current system, mapping user data, and ensuring backwards compatibility", Status = ActionItemStatus.Active, Priority = Priority.High, ProjectId = Project001, ContextId = ContextComputer, EnergyLevel = EnergyLevel.High, EstimatedMinutes = 480, IsNextAction = false, Deadline = baseDate.AddDays(14), CreatedAt = baseDate.AddDays(-3) },

            // === NO DESCRIPTION (minimal cards) ===
            new() { Id = Action030, Title = "Quick task", Status = ActionItemStatus.Active, Priority = Priority.Low, ContextId = ContextComputer, IsNextAction = true, CreatedAt = baseDate.AddHours(-2) },
            new() { Id = Action031, Title = "Another quick one", Status = ActionItemStatus.Active, Priority = Priority.Normal, ContextId = ContextErrands, IsNextAction = true, CreatedAt = baseDate.AddHours(-1) },
        };

        context.ActionItems.AddRange(actions);

        // ===== SOMEDAY/MAYBE ITEMS - Various categories and review dates =====
        var somedayMaybeItems = new List<SomedayMaybeItem>
        {
            // Travel - mix of review dates
            new() { Id = Someday001, Title = "Visit Japan", Description = "Cherry blossom season trip - spring would be ideal", Category = "Travel", ReviewDate = baseDate.AddDays(-7), CreatedAt = baseDate.AddDays(-60) }, // Past - due for review
            new() { Id = Someday002, Title = "Road trip to national parks", Description = "Visit Yellowstone, Grand Canyon, Zion", Category = "Travel", ReviewDate = baseDate.AddDays(30), CreatedAt = baseDate.AddDays(-45) },
            new() { Id = Someday003, Title = "Learn to scuba dive", Description = "Get PADI certification for tropical vacations", Category = "Travel", CreatedAt = baseDate.AddDays(-30) }, // No review date

            // Learning - various states
            new() { Id = Someday004, Title = "Learn piano", Description = "Always wanted to play classical pieces", Category = "Learning", ReviewDate = baseDate.AddDays(-14), CreatedAt = baseDate.AddDays(-90) }, // Past - due for review
            new() { Id = Someday005, Title = "Take photography course", Description = "Improve composition and lighting skills", Category = "Learning", ReviewDate = baseDate.AddDays(60), CreatedAt = baseDate.AddDays(-20) },
            new() { Id = Someday006, Title = "Read 'Thinking, Fast and Slow'", Description = "Been on my reading list forever", Category = "Learning", CreatedAt = baseDate.AddDays(-100) },
            new() { Id = Someday007, Title = "Learn Rust programming", Description = "Systems programming for performance-critical apps", Category = "Learning", ReviewDate = baseDate.AddDays(14), CreatedAt = baseDate.AddDays(-15) },

            // Home Improvement
            new() { Id = Someday008, Title = "Build backyard deck", Description = "Outdoor entertaining space, maybe with a pergola", Category = "Home Improvement", ReviewDate = baseDate.AddDays(-3), CreatedAt = baseDate.AddDays(-120) }, // Past - due for review
            new() { Id = Someday009, Title = "Convert garage to home gym", Description = "Need rubber flooring, rack, weights", Category = "Home Improvement", ReviewDate = baseDate.AddDays(90), CreatedAt = baseDate.AddDays(-30) },
            new() { Id = Someday010, Title = "Install smart home system", Description = "Lights, thermostat, security cameras", Category = "Home Improvement", CreatedAt = baseDate.AddDays(-50) },

            // Career/Professional
            new() { Id = Someday011, Title = "Get AWS certification", Description = "Solutions Architect Associate level", Category = "Career", ReviewDate = baseDate.AddDays(-21), CreatedAt = baseDate.AddDays(-180) }, // Past - due for review
            new() { Id = Someday012, Title = "Start a tech blog", Description = "Share learnings and build personal brand", Category = "Career", ReviewDate = baseDate.AddDays(45), CreatedAt = baseDate.AddDays(-40) },
            new() { Id = Someday013, Title = "Attend a tech conference", Description = "NDC, .NET Conf, or similar", Category = "Career", CreatedAt = baseDate.AddDays(-25) },

            // Health/Fitness
            new() { Id = Someday014, Title = "Train for a marathon", Description = "26.2 miles - start with half marathon first", Category = "Health", ReviewDate = baseDate.AddDays(120), CreatedAt = baseDate.AddDays(-60) },
            new() { Id = Someday015, Title = "Try rock climbing", Description = "Indoor bouldering gym nearby", Category = "Health", CreatedAt = baseDate.AddDays(-10) },

            // Hobbies/Creative
            new() { Id = Someday016, Title = "Build a custom mechanical keyboard", Description = "Cherry MX switches, custom keycaps", Category = "Hobbies", ReviewDate = baseDate.AddDays(-1), CreatedAt = baseDate.AddDays(-35) }, // Past - due for review
            new() { Id = Someday017, Title = "Learn woodworking", Description = "Start with small projects like cutting boards", Category = "Hobbies", ReviewDate = baseDate.AddDays(180), CreatedAt = baseDate.AddDays(-80) },
            new() { Id = Someday018, Title = "Restore vintage car", Description = "Always wanted a classic Mustang", Category = "Hobbies", CreatedAt = baseDate.AddDays(-200) },

            // Financial
            new() { Id = Someday019, Title = "Research real estate investing", Description = "Rental properties vs REITs", Category = "Financial", ReviewDate = baseDate.AddDays(30), CreatedAt = baseDate.AddDays(-45) },
            new() { Id = Someday020, Title = "Create passive income streams", Description = "Dividends, digital products, etc.", Category = "Financial", CreatedAt = baseDate.AddDays(-90) },

            // No category (edge cases)
            new() { Id = Someday021, Title = "Vague idea to explore later", Description = "Not sure what category this belongs to", CreatedAt = baseDate.AddDays(-5) },
            new() { Id = Someday022, Title = "Something interesting I heard about", CreatedAt = baseDate.AddDays(-2) }, // No description either
        };

        context.SomedayMaybeItems.AddRange(somedayMaybeItems);

        // ===== TAGS for Reference Items =====
        var tags = new List<Tag>
        {
            new() { Id = Tag001, Name = "Work", Description = "Work-related reference materials" },
            new() { Id = Tag002, Name = "Personal", Description = "Personal reference materials" },
            new() { Id = Tag003, Name = "Finance", Description = "Financial documents and resources" },
            new() { Id = Tag004, Name = "Health", Description = "Health and medical information" },
            new() { Id = Tag005, Name = "Tech", Description = "Technical documentation and resources" },
            new() { Id = Tag006, Name = "Legal", Description = "Legal documents and contracts" },
            new() { Id = Tag007, Name = "Travel", Description = "Travel documents and guides" },
            new() { Id = Tag008, Name = "Recipes", Description = "Cooking recipes and meal ideas" },
            new() { Id = Tag009, Name = "Home", Description = "Home maintenance and improvement" },
            new() { Id = Tag010, Name = "Archived", Description = "Old items kept for reference" },
        };

        context.Tags.AddRange(tags);

        // ===== REFERENCE ITEMS - Various types with tags =====
        var referenceItems = new List<ReferenceItem>
        {
            // Documents/Files
            new() { Id = Reference001, Title = "Home Insurance Policy 2024", Description = "Annual policy document - expires Dec 2024", FilePath = "/documents/insurance/home-policy-2024.pdf", CreatedAt = baseDate.AddDays(-90) },
            new() { Id = Reference002, Title = "Employment Contract", Description = "Current employment agreement", FilePath = "/documents/work/employment-contract.pdf", CreatedAt = baseDate.AddDays(-365) },
            new() { Id = Reference003, Title = "Mortgage Documents", Description = "Original mortgage paperwork and amendments", FilePath = "/documents/finance/mortgage/", CreatedAt = baseDate.AddDays(-730) },
            new() { Id = Reference004, Title = "Car Title", Description = "Vehicle registration and title", FilePath = "/documents/auto/car-title.pdf", CreatedAt = baseDate.AddDays(-400) },

            // Links/URLs
            new() { Id = Reference005, Title = "Blazor Documentation", Description = "Official Microsoft Blazor docs - bookmarked for reference", FilePath = "https://learn.microsoft.com/aspnet/core/blazor", CreatedAt = baseDate.AddDays(-30) },
            new() { Id = Reference006, Title = "GTD Methodology Guide", Description = "David Allen's Getting Things Done overview", FilePath = "https://gettingthingsdone.com/what-is-gtd/", CreatedAt = baseDate.AddDays(-180) },
            new() { Id = Reference007, Title = "401k Provider Login", Description = "Retirement account portal", FilePath = "https://www.fidelity.com/", CreatedAt = baseDate.AddDays(-200) },
            new() { Id = Reference008, Title = "Health Insurance Portal", Description = "Claims and benefits", FilePath = "https://www.anthem.com/", CreatedAt = baseDate.AddDays(-150) },

            // Notes/Text reference
            new() { Id = Reference009, Title = "WiFi Passwords", Description = "Home: MyNetwork123\nGuest: Welcome2024\nOffice: WorkNet456", CreatedAt = baseDate.AddDays(-60) },
            new() { Id = Reference010, Title = "Emergency Contacts", Description = "Doctor: 555-1234\nPlumber: 555-5678\nElectrician: 555-9012", CreatedAt = baseDate.AddDays(-120) },
            new() { Id = Reference011, Title = "Software License Keys", Description = "Various software licenses for reference", FilePath = "/documents/software/licenses.txt", CreatedAt = baseDate.AddDays(-45) },

            // Recipes
            new() { Id = Reference012, Title = "Grandma's Lasagna Recipe", Description = "Secret family recipe - use fresh basil!", CreatedAt = baseDate.AddDays(-500) },
            new() { Id = Reference013, Title = "Sourdough Bread Guide", Description = "Detailed instructions for perfect sourdough", FilePath = "https://www.kingarthurflour.com/recipes/sourdough", CreatedAt = baseDate.AddDays(-80) },

            // Travel info
            new() { Id = Reference014, Title = "Passport Information", Description = "Passport #: ABC123456, Expires: 2028-05-15", CreatedAt = baseDate.AddDays(-300) },
            new() { Id = Reference015, Title = "Frequent Flyer Numbers", Description = "Delta: 1234567890\nUnited: 0987654321\nAmerican: 1122334455", CreatedAt = baseDate.AddDays(-250) },

            // Home maintenance
            new() { Id = Reference016, Title = "HVAC Filter Size", Description = "20x25x1 - replace every 3 months", CreatedAt = baseDate.AddDays(-100) },
            new() { Id = Reference017, Title = "Paint Colors Used", Description = "Living room: Sherwin Williams SW7015 Repose Gray\nBedroom: Benjamin Moore OC-17 White Dove", CreatedAt = baseDate.AddDays(-400) },
            new() { Id = Reference018, Title = "Appliance Manuals", Description = "Collection of PDF manuals for home appliances", FilePath = "/documents/home/manuals/", CreatedAt = baseDate.AddDays(-350) },

            // Tech references
            new() { Id = Reference019, Title = "Server Configuration Notes", Description = "Production server setup and config details", FilePath = "/documents/work/server-config.md", CreatedAt = baseDate.AddDays(-20) },
            new() { Id = Reference020, Title = "API Keys Reference", Description = "Development API keys (non-production)", FilePath = "/documents/dev/api-keys.enc", CreatedAt = baseDate.AddDays(-15) },

            // No file path (just notes)
            new() { Id = Reference021, Title = "Meeting Notes - Project Kickoff", Description = "Key decisions from Jan 15 kickoff meeting:\n- Timeline: 3 months\n- Budget: $50k\n- Lead: Sarah", CreatedAt = baseDate.AddDays(-10) },
            new() { Id = Reference022, Title = "Book Recommendations", Description = "To read: Atomic Habits, Deep Work, The Pragmatic Programmer", CreatedAt = baseDate.AddDays(-5) },
        };

        context.ReferenceItems.AddRange(referenceItems);

        // ===== REFERENCE TAGS (many-to-many relationships) =====
        var referenceTags = new List<ReferenceTag>
        {
            // Home Insurance - Personal, Finance, Legal
            new() { ReferenceItemId = Reference001, TagId = Tag002 },
            new() { ReferenceItemId = Reference001, TagId = Tag003 },
            new() { ReferenceItemId = Reference001, TagId = Tag006 },

            // Employment Contract - Work, Legal
            new() { ReferenceItemId = Reference002, TagId = Tag001 },
            new() { ReferenceItemId = Reference002, TagId = Tag006 },

            // Mortgage - Finance, Legal, Home
            new() { ReferenceItemId = Reference003, TagId = Tag003 },
            new() { ReferenceItemId = Reference003, TagId = Tag006 },
            new() { ReferenceItemId = Reference003, TagId = Tag009 },

            // Car Title - Personal, Legal
            new() { ReferenceItemId = Reference004, TagId = Tag002 },
            new() { ReferenceItemId = Reference004, TagId = Tag006 },

            // Blazor Docs - Tech, Work
            new() { ReferenceItemId = Reference005, TagId = Tag005 },
            new() { ReferenceItemId = Reference005, TagId = Tag001 },

            // GTD Guide - Personal, Work
            new() { ReferenceItemId = Reference006, TagId = Tag002 },
            new() { ReferenceItemId = Reference006, TagId = Tag001 },

            // 401k - Finance
            new() { ReferenceItemId = Reference007, TagId = Tag003 },

            // Health Insurance - Health, Finance
            new() { ReferenceItemId = Reference008, TagId = Tag004 },
            new() { ReferenceItemId = Reference008, TagId = Tag003 },

            // WiFi Passwords - Home, Tech
            new() { ReferenceItemId = Reference009, TagId = Tag009 },
            new() { ReferenceItemId = Reference009, TagId = Tag005 },

            // Emergency Contacts - Personal, Health, Home
            new() { ReferenceItemId = Reference010, TagId = Tag002 },
            new() { ReferenceItemId = Reference010, TagId = Tag004 },
            new() { ReferenceItemId = Reference010, TagId = Tag009 },

            // Software Licenses - Tech, Work
            new() { ReferenceItemId = Reference011, TagId = Tag005 },
            new() { ReferenceItemId = Reference011, TagId = Tag001 },

            // Recipes - Recipes tag only
            new() { ReferenceItemId = Reference012, TagId = Tag008 },
            new() { ReferenceItemId = Reference013, TagId = Tag008 },

            // Travel info - Travel, Personal
            new() { ReferenceItemId = Reference014, TagId = Tag007 },
            new() { ReferenceItemId = Reference014, TagId = Tag002 },
            new() { ReferenceItemId = Reference015, TagId = Tag007 },

            // Home maintenance - Home
            new() { ReferenceItemId = Reference016, TagId = Tag009 },
            new() { ReferenceItemId = Reference017, TagId = Tag009 },
            new() { ReferenceItemId = Reference018, TagId = Tag009 },

            // Tech references - Tech, Work
            new() { ReferenceItemId = Reference019, TagId = Tag005 },
            new() { ReferenceItemId = Reference019, TagId = Tag001 },
            new() { ReferenceItemId = Reference020, TagId = Tag005 },
            new() { ReferenceItemId = Reference020, TagId = Tag001 },

            // Meeting notes - Work
            new() { ReferenceItemId = Reference021, TagId = Tag001 },

            // Book recommendations - Personal
            new() { ReferenceItemId = Reference022, TagId = Tag002 },
        };

        context.ReferenceTags.AddRange(referenceTags);
    }
}
