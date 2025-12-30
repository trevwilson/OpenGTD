using GTDApp.Features.Contexts;
using GTDApp.Features.Inbox;
using GTDApp.Features.Projects;
using GTDApp.Shared;

namespace GTDApp.Tests.Features.Inbox;

/// <summary>
/// Unit tests for InboxParserService.
/// </summary>
public class InboxParserServiceTests
{
    private readonly InboxParserService _parser;
    private readonly List<ContextDto> _contexts;
    private readonly List<ProjectDto> _projects;

    public InboxParserServiceTests()
    {
        _parser = new InboxParserService();

        _contexts = new List<ContextDto>
        {
            new() { Id = 1, Name = "phone", DisplayName = "@phone" },
            new() { Id = 2, Name = "computer", DisplayName = "@computer" },
            new() { Id = 3, Name = "errands", DisplayName = "@errands" },
            new() { Id = 4, Name = "home", DisplayName = "@home" },
            new() { Id = 5, Name = "office", DisplayName = "@office" }
        };

        _projects = new List<ProjectDto>
        {
            new() { Id = 10, Title = "Finance" },
            new() { Id = 11, Title = "Website Redesign" },
            new() { Id = 12, Title = "Q3 Planning" }
        };
    }

    #region Basic Parsing

    [Fact]
    public void Parse_EmptyInput_ReturnsEmptyResult()
    {
        var result = _parser.Parse("", _contexts, _projects);

        result.CleanedTitle.Should().BeEmpty();
        result.ContextId.Should().BeNull();
        result.ProjectId.Should().BeNull();
    }

    [Fact]
    public void Parse_WhitespaceInput_ReturnsEmptyResult()
    {
        var result = _parser.Parse("   ", _contexts, _projects);

        result.CleanedTitle.Should().BeEmpty();
    }

    [Fact]
    public void Parse_NoTokens_ReturnsOriginalText()
    {
        var result = _parser.Parse("Call dentist about appointment", _contexts, _projects);

        result.CleanedTitle.Should().Be("Call dentist about appointment");
        result.ContextId.Should().BeNull();
        result.ProjectId.Should().BeNull();
    }

    #endregion

    #region Context Parsing (@token)

    [Fact]
    public void Parse_ContextToken_ExtractsAndStrips()
    {
        var result = _parser.Parse("Call dentist @phone", _contexts, _projects);

        result.CleanedTitle.Should().Be("Call dentist");
        result.ContextId.Should().Be(1);
    }

    [Fact]
    public void Parse_ContextAtStart_ExtractsAndStrips()
    {
        var result = _parser.Parse("@phone call dentist", _contexts, _projects);

        result.CleanedTitle.Should().Be("call dentist");
        result.ContextId.Should().Be(1);
    }

    [Fact]
    public void Parse_ContextInMiddle_ExtractsAndStrips()
    {
        var result = _parser.Parse("Call @phone dentist today", _contexts, _projects);

        result.CleanedTitle.Should().Be("Call dentist today");
        result.ContextId.Should().Be(1);
    }

    [Fact]
    public void Parse_UnknownContext_LeavesInText()
    {
        var result = _parser.Parse("Call dentist @unknown", _contexts, _projects);

        result.CleanedTitle.Should().Be("Call dentist @unknown");
        result.ContextId.Should().BeNull();
    }

    [Fact]
    public void Parse_CaseInsensitiveContext_Matches()
    {
        var result = _parser.Parse("Call dentist @PHONE", _contexts, _projects);

        result.CleanedTitle.Should().Be("Call dentist");
        result.ContextId.Should().Be(1);
    }

    [Fact]
    public void Parse_MultipleContexts_LastOneWins()
    {
        var result = _parser.Parse("@phone call dentist @home", _contexts, _projects);

        result.CleanedTitle.Should().Be("call dentist");
        result.ContextId.Should().Be(4); // @home is last
    }

    #endregion

    #region Project Parsing (+token and #token)

    [Fact]
    public void Parse_ProjectWithPlus_ExtractsAndStrips()
    {
        var result = _parser.Parse("Review Q3 numbers +finance", _contexts, _projects);

        result.CleanedTitle.Should().Be("Review Q3 numbers");
        result.ProjectId.Should().Be(10);
    }

    [Fact]
    public void Parse_ProjectWithHash_ExtractsAndStrips()
    {
        var result = _parser.Parse("Review Q3 numbers #finance", _contexts, _projects);

        result.CleanedTitle.Should().Be("Review Q3 numbers");
        result.ProjectId.Should().Be(10);
    }

    [Fact]
    public void Parse_ProjectWithHyphens_MatchesSpaces()
    {
        // "Website Redesign" normalized to "website-redesign"
        var result = _parser.Parse("Update homepage +website-redesign", _contexts, _projects);

        result.CleanedTitle.Should().Be("Update homepage");
        result.ProjectId.Should().Be(11);
    }

    [Fact]
    public void Parse_UnknownProject_LeavesInText()
    {
        var result = _parser.Parse("Do something +unknown-project", _contexts, _projects);

        result.CleanedTitle.Should().Be("Do something +unknown-project");
        result.ProjectId.Should().BeNull();
    }

    #endregion

    #region New Project Parsing (+new:name)

    [Fact]
    public void Parse_NewProject_ExtractsPendingName()
    {
        var result = _parser.Parse("Plan vacation +new:summer-trip", _contexts, _projects);

        result.CleanedTitle.Should().Be("Plan vacation");
        result.PendingProjectName.Should().Be("summer-trip");
        result.ProjectId.Should().BeNull();
    }

    [Fact]
    public void Parse_NewProjectCaseInsensitive_Works()
    {
        var result = _parser.Parse("Plan vacation +NEW:summer-trip", _contexts, _projects);

        result.CleanedTitle.Should().Be("Plan vacation");
        result.PendingProjectName.Should().Be("summer-trip");
    }

    #endregion

    #region Priority Parsing (!token)

    [Theory]
    [InlineData("!high", Priority.High)]
    [InlineData("!urgent", Priority.Urgent)]
    [InlineData("!low", Priority.Low)]
    [InlineData("!normal", Priority.Normal)]
    [InlineData("!3", Priority.High)]
    [InlineData("!4", Priority.Urgent)]
    [InlineData("!1", Priority.Low)]
    [InlineData("!2", Priority.Normal)]
    public void Parse_Priority_ExtractsCorrectly(string token, Priority expected)
    {
        var result = _parser.Parse($"Important task {token}", _contexts, _projects);

        result.CleanedTitle.Should().Be("Important task");
        result.Priority.Should().Be(expected);
    }

    [Fact]
    public void Parse_PriorityCaseInsensitive_Works()
    {
        var result = _parser.Parse("Important task !HIGH", _contexts, _projects);

        result.Priority.Should().Be(Priority.High);
    }

    #endregion

    #region Destination Parsing (~token)

    [Theory]
    [InlineData("~someday", ProcessingDestination.SomedayMaybe)]
    [InlineData("~later", ProcessingDestination.SomedayMaybe)]
    [InlineData("~maybe", ProcessingDestination.SomedayMaybe)]
    [InlineData("~ref", ProcessingDestination.Reference)]
    [InlineData("~reference", ProcessingDestination.Reference)]
    [InlineData("~trash", ProcessingDestination.Trash)]
    [InlineData("~delete", ProcessingDestination.Trash)]
    public void Parse_Destination_ExtractsCorrectly(string token, ProcessingDestination expected)
    {
        var result = _parser.Parse($"Learn Spanish {token}", _contexts, _projects);

        result.CleanedTitle.Should().Be("Learn Spanish");
        result.Destination.Should().Be(expected);
    }

    #endregion

    #region Time Estimate Parsing

    [Theory]
    [InlineData("5min", 5)]
    [InlineData("5m", 5)]
    [InlineData("5 min", 5)]
    [InlineData("5 minutes", 5)]
    [InlineData("30min", 30)]
    [InlineData("15m", 15)]
    public void Parse_Minutes_ExtractsCorrectly(string token, int expectedMinutes)
    {
        var result = _parser.Parse($"Quick task {token}", _contexts, _projects);

        result.CleanedTitle.Should().Be("Quick task");
        result.TimeMinutes.Should().Be(expectedMinutes);
    }

    [Theory]
    [InlineData("1h", 60)]
    [InlineData("2h", 120)]
    [InlineData("1hr", 60)]
    [InlineData("2 hours", 120)]
    public void Parse_Hours_ConvertsToMinutes(string token, int expectedMinutes)
    {
        var result = _parser.Parse($"Long task {token}", _contexts, _projects);

        result.CleanedTitle.Should().Be("Long task");
        result.TimeMinutes.Should().Be(expectedMinutes);
    }

    #endregion

    #region Due Date Parsing

    [Fact]
    public void Parse_DueToday_ReturnsToday()
    {
        var result = _parser.Parse("Urgent task due:today", _contexts, _projects);

        result.CleanedTitle.Should().Be("Urgent task");
        result.DueDate.Should().Be(DateOnly.FromDateTime(DateTime.Today));
    }

    [Fact]
    public void Parse_DueTomorrow_ReturnsTomorrow()
    {
        var result = _parser.Parse("Task due:tomorrow", _contexts, _projects);

        result.DueDate.Should().Be(DateOnly.FromDateTime(DateTime.Today.AddDays(1)));
    }

    [Fact]
    public void Parse_DueWeekday_ReturnsNextOccurrence()
    {
        var result = _parser.Parse("Meeting due:monday", _contexts, _projects);

        result.DueDate.Should().NotBeNull();
        result.DueDate!.Value.DayOfWeek.Should().Be(DayOfWeek.Monday);
        result.DueDate!.Value.Should().BeOnOrAfter(DateOnly.FromDateTime(DateTime.Today));
    }

    [Fact]
    public void Parse_DueIsoDate_ParsesCorrectly()
    {
        var result = _parser.Parse("Task due:2025-06-15", _contexts, _projects);

        result.DueDate.Should().Be(new DateOnly(2025, 6, 15));
    }

    [Fact]
    public void Parse_DueNextWeek_ReturnsSevenDaysAhead()
    {
        var result = _parser.Parse("Task due:next-week", _contexts, _projects);

        result.DueDate.Should().Be(DateOnly.FromDateTime(DateTime.Today.AddDays(7)));
    }

    #endregion

    #region Combined Token Tests

    [Fact]
    public void Parse_MultipleTokens_ExtractsAll()
    {
        var result = _parser.Parse("Call dentist @phone +finance 5min !high", _contexts, _projects);

        result.CleanedTitle.Should().Be("Call dentist");
        result.ContextId.Should().Be(1);
        result.ProjectId.Should().Be(10);
        result.TimeMinutes.Should().Be(5);
        result.Priority.Should().Be(Priority.High);
    }

    [Fact]
    public void Parse_AllTokenTypes_ExtractsAll()
    {
        var result = _parser.Parse("Task @phone +finance 30min !high due:tomorrow", _contexts, _projects);

        result.CleanedTitle.Should().Be("Task");
        result.ContextId.Should().Be(1);
        result.ProjectId.Should().Be(10);
        result.TimeMinutes.Should().Be(30);
        result.Priority.Should().Be(Priority.High);
        result.DueDate.Should().Be(DateOnly.FromDateTime(DateTime.Today.AddDays(1)));
    }

    [Fact]
    public void Parse_TokensWithExtraWhitespace_CleansUp()
    {
        var result = _parser.Parse("  Call   @phone   dentist   5min  ", _contexts, _projects);

        result.CleanedTitle.Should().Be("Call dentist");
        result.ContextId.Should().Be(1);
        result.TimeMinutes.Should().Be(5);
    }

    [Fact]
    public void Parse_SomedayDestination_FullExample()
    {
        var result = _parser.Parse("Learn Spanish ~someday", _contexts, _projects);

        result.CleanedTitle.Should().Be("Learn Spanish");
        result.Destination.Should().Be(ProcessingDestination.SomedayMaybe);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void Parse_EmailAddressNotTreatedAsContext()
    {
        // This is a known limitation - email addresses with @ will be parsed
        // In practice, users would put email in description, not title
        var result = _parser.Parse("Email john@example.com", _contexts, _projects);

        // The @example.com won't match any context, so stays in text
        result.CleanedTitle.Should().Contain("john@example.com");
    }

    [Fact]
    public void Parse_HashtagWithNumber_NotTreatedAsProject()
    {
        var result = _parser.Parse("Review #123 ticket", _contexts, _projects);

        // #123 doesn't match any project, stays in text
        result.CleanedTitle.Should().Be("Review #123 ticket");
        result.ProjectId.Should().BeNull();
    }

    #endregion
}
