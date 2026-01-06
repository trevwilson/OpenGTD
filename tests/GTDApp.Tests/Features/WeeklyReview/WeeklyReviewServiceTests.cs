using GTDApp.Features.Actions;
using GTDApp.Features.Inbox;
using GTDApp.Features.Projects;
using GTDApp.Features.SomedayMaybe;
using GTDApp.Features.WeeklyReview;
using GTDApp.Shared.Persistence;
using GTDApp.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace GTDApp.Tests.Features.WeeklyReview;

/// <summary>
/// Unit tests for WeeklyReviewService.
/// </summary>
public class WeeklyReviewServiceTests : IDisposable
{
    private readonly string _databaseName;
    private readonly GTDDbContext _context;
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly Mock<ILogger<WeeklyReviewService>> _loggerMock;
    private readonly Mock<IInboxService> _inboxServiceMock;
    private readonly Mock<IProjectService> _projectServiceMock;
    private readonly Mock<IActionService> _actionServiceMock;
    private readonly Mock<ISomedayMaybeService> _somedayMaybeServiceMock;
    private readonly WeeklyReviewService _service;

    public WeeklyReviewServiceTests()
    {
        _databaseName = Guid.NewGuid().ToString();
        _context = TestDbContextFactory.CreateInMemoryContext(_databaseName);
        _contextFactory = TestDbContextFactory.CreateFactory(_context, _databaseName);
        _loggerMock = new Mock<ILogger<WeeklyReviewService>>();
        _inboxServiceMock = new Mock<IInboxService>();
        _projectServiceMock = new Mock<IProjectService>();
        _actionServiceMock = new Mock<IActionService>();
        _somedayMaybeServiceMock = new Mock<ISomedayMaybeService>();
        _service = new WeeklyReviewService(
            _contextFactory,
            _inboxServiceMock.Object,
            _projectServiceMock.Object,
            _actionServiceMock.Object,
            _somedayMaybeServiceMock.Object,
            _loggerMock.Object);
    }

    private static ActionItemDto CreateTestAction(bool isNextAction = false, ActionItemStatus status = ActionItemStatus.Active) =>
        new() { Id = 1, Title = "Test Action", Status = status, IsNextAction = isNextAction };

    [Test]
    public async Task GetReviewSummaryAsync_ReturnsCorrectInboxCount()
    {
        // Arrange
        _inboxServiceMock
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(5);

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<ProjectDto>());

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<ProjectDto>());

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>());

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItemDto>());

        // Act
        var result = await _service.GetReviewSummaryAsync();

        // Assert
        result.UnprocessedInboxCount.Should().Be(5);
    }

    [Test]
    public async Task GetReviewSummaryAsync_IdentifiesProjectsWithoutNextActions()
    {
        // Arrange
        var projectWithoutNextAction = new ProjectDto
        {
            Id = 1,
            Title = "Project Without Next Action",
            Status = ProjectStatus.Active,
            ActionItems = [],
            NextActions = []
        };

        var nextAction = CreateTestAction(isNextAction: true);
        var projectWithNextAction = new ProjectDto
        {
            Id = 2,
            Title = "Project With Next Action",
            Status = ProjectStatus.Active,
            ActionItems = [nextAction],
            NextActions = [nextAction]
        };

        _inboxServiceMock
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(0);

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<ProjectDto> { projectWithoutNextAction, projectWithNextAction });

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<ProjectDto>());

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>());

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItemDto>());

        // Act
        var result = await _service.GetReviewSummaryAsync();

        // Assert
        result.ProjectsNeedingAttention.Should().HaveCount(1);
        result.ProjectsNeedingAttention[0].Id.Should().Be(1);
        result.ProjectsNeedingAttention[0].ReviewNote.Should().Contain("No next actions");
        result.ActiveProjectsWithoutNextActions.Should().Be(1);
    }

    [Test]
    public async Task GetReviewSummaryAsync_IdentifiesProjectsOnHold()
    {
        // Arrange
        var onHoldProject = new ProjectDto
        {
            Id = 1,
            Title = "On Hold Project",
            Status = ProjectStatus.OnHold,
            ActionItems = [],
            NextActions = []
        };

        _inboxServiceMock
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(0);

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<ProjectDto>());

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<ProjectDto> { onHoldProject });

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>());

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItemDto>());

        // Act
        var result = await _service.GetReviewSummaryAsync();

        // Assert
        result.ProjectsNeedingAttention.Should().HaveCount(1);
        result.ProjectsNeedingAttention[0].Id.Should().Be(1);
        result.ProjectsNeedingAttention[0].Status.Should().Be(ProjectStatus.OnHold);
        result.ProjectsNeedingAttention[0].ReviewNote.Should().Contain("on hold");
    }

    [Test]
    public async Task GetReviewSummaryAsync_IdentifiesProjectsWithAllTasksCompleted()
    {
        // Arrange
        var completedAction = CreateTestAction(status: ActionItemStatus.Completed);
        var projectWithAllCompleted = new ProjectDto
        {
            Id = 1,
            Title = "All Done Project",
            Status = ProjectStatus.Active,
            ActionItems = [completedAction],
            NextActions = []
        };

        _inboxServiceMock
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(0);

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<ProjectDto> { projectWithAllCompleted });

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<ProjectDto>());

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>());

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItemDto>());

        // Act
        var result = await _service.GetReviewSummaryAsync();

        // Assert
        result.ProjectsNeedingAttention.Should().HaveCount(1);
        result.ProjectsNeedingAttention[0].Id.Should().Be(1);
        result.ProjectsNeedingAttention[0].ReviewNote.Should().Contain("All tasks completed");
        result.ProjectsNeedingAttention[0].HasAllTasksCompleted.Should().BeTrue();
    }

    [Test]
    public async Task GetReviewSummaryAsync_IdentifiesProjectsWithAllTasksWaiting()
    {
        // Arrange
        var waitingAction = CreateTestAction(status: ActionItemStatus.Waiting);
        var projectWithAllWaiting = new ProjectDto
        {
            Id = 1,
            Title = "All Waiting Project",
            Status = ProjectStatus.Active,
            ActionItems = [waitingAction],
            NextActions = []
        };

        _inboxServiceMock
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(0);

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<ProjectDto> { projectWithAllWaiting });

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<ProjectDto>());

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>());

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItemDto>());

        // Act
        var result = await _service.GetReviewSummaryAsync();

        // Assert
        result.ProjectsNeedingAttention.Should().HaveCount(1);
        result.ProjectsNeedingAttention[0].Id.Should().Be(1);
        result.ProjectsNeedingAttention[0].ReviewNote.Should().Contain("All tasks waiting");
        result.ProjectsNeedingAttention[0].HasOnlyWaitingTasks.Should().BeTrue();
    }

    [Test]
    public async Task GetReviewSummaryAsync_IdentifiesProjectsApproachingDeadline()
    {
        // Arrange
        var nextAction = CreateTestAction(isNextAction: true);
        var projectApproachingDeadline = new ProjectDto
        {
            Id = 1,
            Title = "Project Approaching Deadline",
            Status = ProjectStatus.Active,
            ActionItems = [nextAction],
            NextActions = [nextAction],
            Deadline = DateTime.UtcNow.AddDays(5) // Within 7 days
        };

        _inboxServiceMock
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(0);

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<ProjectDto> { projectApproachingDeadline });

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<ProjectDto>());

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>());

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItemDto>());

        // Act
        var result = await _service.GetReviewSummaryAsync();

        // Assert
        result.ProjectsNeedingAttention.Should().HaveCount(1);
        result.ProjectsNeedingAttention[0].IsApproachingDeadline.Should().BeTrue();
        result.ProjectsNeedingAttention[0].ReviewNote.Should().Contain("approaching");
    }

    [Test]
    public async Task GetReviewSummaryAsync_IdentifiesOverdueActions()
    {
        // Arrange
        var overdueAction = new ActionItemDto
        {
            Id = 1,
            Title = "Overdue Action",
            Status = ActionItemStatus.Active,
            Deadline = DateTime.UtcNow.AddDays(-5) // Past deadline
        };

        var futureAction = new ActionItemDto
        {
            Id = 2,
            Title = "Future Action",
            Status = ActionItemStatus.Active,
            Deadline = DateTime.UtcNow.AddDays(5) // Future deadline
        };

        _inboxServiceMock
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(0);

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<ProjectDto>());

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<ProjectDto>());

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto> { overdueAction, futureAction });

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItemDto>());

        // Act
        var result = await _service.GetReviewSummaryAsync();

        // Assert
        result.OverdueActions.Should().HaveCount(1);
        result.OverdueActions[0].Id.Should().Be(1);
        result.OverdueActions[0].Title.Should().Be("Overdue Action");
    }

    [Test]
    public async Task GetReviewSummaryAsync_IdentifiesBlockedActions()
    {
        // Arrange
        var blockedAction = new ActionItemDto
        {
            Id = 1,
            Title = "Blocked Action",
            Status = ActionItemStatus.Active,
            IsBlocked = true
        };

        var unblockedAction = new ActionItemDto
        {
            Id = 2,
            Title = "Unblocked Action",
            Status = ActionItemStatus.Active,
            IsBlocked = false
        };

        _inboxServiceMock
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(0);

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<ProjectDto>());

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<ProjectDto>());

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto> { blockedAction, unblockedAction });

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItemDto>());

        // Act
        var result = await _service.GetReviewSummaryAsync();

        // Assert
        result.BlockedActions.Should().HaveCount(1);
        result.BlockedActions[0].Id.Should().Be(1);
        result.BlockedActions[0].Title.Should().Be("Blocked Action");
    }

    [Test]
    public async Task GetReviewSummaryAsync_ReturnsSomedayMaybeItemsDueForReview()
    {
        // Arrange
        var itemDueForReview = new SomedayMaybeItemDto
        {
            Id = 1,
            Title = "Item Due for Review",
            ReviewDate = DateTime.UtcNow.AddDays(-1)
        };

        _inboxServiceMock
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(0);

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<ProjectDto>());

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<ProjectDto>());

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>());

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItemDto> { itemDueForReview });

        // Act
        var result = await _service.GetReviewSummaryAsync();

        // Assert
        result.ItemsDueForReview.Should().HaveCount(1);
        result.ItemsDueForReview[0].Id.Should().Be(1);
        result.ItemsDueForReview[0].Title.Should().Be("Item Due for Review");
    }

    [Test]
    public async Task GetReviewSummaryAsync_ReturnsLastReviewDate()
    {
        // Arrange
        var reviewLog1 = new ReviewLog
        {
            Id = 1,
            ReviewDate = DateTime.UtcNow.AddDays(-14),
            CreatedAt = DateTime.UtcNow.AddDays(-14)
        };

        var reviewLog2 = new ReviewLog
        {
            Id = 2,
            ReviewDate = DateTime.UtcNow.AddDays(-7),
            CreatedAt = DateTime.UtcNow.AddDays(-7)
        };

        _context.ReviewLogs.AddRange(reviewLog1, reviewLog2);
        await _context.SaveChangesAsync();

        _inboxServiceMock
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(0);

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<ProjectDto>());

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<ProjectDto>());

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>());

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItemDto>());

        // Act
        var result = await _service.GetReviewSummaryAsync();

        // Assert
        result.LastReviewDate.Should().NotBeNull();
        result.LastReviewDate!.Value.Date.Should().Be(reviewLog2.ReviewDate.Date);
    }

    [Test]
    public async Task GetReviewSummaryAsync_ReturnsNullLastReviewDate_WhenNoReviews()
    {
        // Arrange
        _inboxServiceMock
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(0);

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<ProjectDto>());

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<ProjectDto>());

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>());

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItemDto>());

        // Act
        var result = await _service.GetReviewSummaryAsync();

        // Assert
        result.LastReviewDate.Should().BeNull();
    }

    [Test]
    public async Task GetProjectsNeedingAttentionAsync_ReturnsOnlyProjectsNeedingAttention()
    {
        // Arrange
        var projectWithoutNextAction = new ProjectDto
        {
            Id = 1,
            Title = "No Next Action",
            Status = ProjectStatus.Active,
            ActionItems = [],
            NextActions = []
        };

        var nextAction = CreateTestAction(isNextAction: true);
        var projectWithNextAction = new ProjectDto
        {
            Id = 2,
            Title = "Has Next Action",
            Status = ProjectStatus.Active,
            ActionItems = [nextAction],
            NextActions = [nextAction]
        };

        var onHoldProject = new ProjectDto
        {
            Id = 3,
            Title = "On Hold",
            Status = ProjectStatus.OnHold,
            ActionItems = [],
            NextActions = []
        };

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<ProjectDto> { projectWithoutNextAction, projectWithNextAction });

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<ProjectDto> { onHoldProject });

        // Act
        var result = await _service.GetProjectsNeedingAttentionAsync();

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(p => p.Id == 1);
        result.Should().Contain(p => p.Id == 3);
        result.Should().NotContain(p => p.Id == 2);
    }

    [Test]
    public async Task MarkReviewCompleteAsync_CreatesReviewLog()
    {
        // Act
        await _service.MarkReviewCompleteAsync();

        // Assert
        using var assertContext = _contextFactory.CreateDbContext();
        var reviewLogs = await assertContext.ReviewLogs.ToListAsync();
        reviewLogs.Should().HaveCount(1);
        reviewLogs[0].ReviewDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}

