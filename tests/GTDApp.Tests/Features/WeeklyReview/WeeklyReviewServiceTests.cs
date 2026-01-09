using GTDApp.Features.Actions;
using GTDApp.Features.Inbox;
using GTDApp.Features.Projects;
using GTDApp.Features.SomedayMaybe;
using GTDApp.Features.WeeklyReview;
using GTDApp.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GTDApp.Tests.Features.WeeklyReview;

/// <summary>
/// Unit tests for WeeklyReviewService.
/// </summary>
public class WeeklyReviewServiceTests : ServiceTestBase
{
    private Mock<ILogger<WeeklyReviewService>> _loggerMock = null!;
    private Mock<IInboxService> _inboxServiceMock = null!;
    private Mock<IProjectService> _projectServiceMock = null!;
    private Mock<IActionService> _actionServiceMock = null!;
    private Mock<ISomedayMaybeService> _somedayMaybeServiceMock = null!;
    private WeeklyReviewService _service = null!;

    [Before(Test)]
    public void SetUpMocks()
    {
        _loggerMock = new Mock<ILogger<WeeklyReviewService>>();
        _inboxServiceMock = new Mock<IInboxService>();
        _projectServiceMock = new Mock<IProjectService>();
        _actionServiceMock = new Mock<IActionService>();
        _somedayMaybeServiceMock = new Mock<ISomedayMaybeService>();
        _service = new WeeklyReviewService(
            ContextFactory,
            _inboxServiceMock.Object,
            _projectServiceMock.Object,
            _actionServiceMock.Object,
            _somedayMaybeServiceMock.Object,
            _loggerMock.Object);
    }

    private static ActionItemDto CreateTestAction(bool isNextAction = false, ActionItemStatus status = ActionItemStatus.Active) =>
        new() { Id = Guid.NewGuid(), Title = "Test Action", Status = status, IsNextAction = isNextAction };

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
        var projectWithoutNextActionId = Guid.NewGuid();
        var projectWithoutNextAction = new ProjectDto
        {
            Id = projectWithoutNextActionId,
            Title = "Project Without Next Action",
            Status = ProjectStatus.Active,
            ActionItems = [],
            NextActions = []
        };

        var nextAction = CreateTestAction(isNextAction: true);
        var projectWithNextAction = new ProjectDto
        {
            Id = Guid.NewGuid(),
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
        result.ProjectsNeedingAttention[0].Id.Should().Be(projectWithoutNextActionId);
        result.ProjectsNeedingAttention[0].ReviewNote.Should().Contain("No next actions");
        result.ActiveProjectsWithoutNextActions.Should().Be(1);
    }

    [Test]
    public async Task GetReviewSummaryAsync_IdentifiesProjectsOnHold()
    {
        // Arrange
        var onHoldProjectId = Guid.NewGuid();
        var onHoldProject = new ProjectDto
        {
            Id = onHoldProjectId,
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
        result.ProjectsNeedingAttention[0].Id.Should().Be(onHoldProjectId);
        result.ProjectsNeedingAttention[0].Status.Should().Be(ProjectStatus.OnHold);
        result.ProjectsNeedingAttention[0].ReviewNote.Should().Contain("on hold");
    }

    [Test]
    public async Task GetReviewSummaryAsync_IdentifiesProjectsWithAllTasksCompleted()
    {
        // Arrange
        var projectId = Guid.NewGuid();
        var completedAction = CreateTestAction(status: ActionItemStatus.Completed);
        var projectWithAllCompleted = new ProjectDto
        {
            Id = projectId,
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
        result.ProjectsNeedingAttention[0].Id.Should().Be(projectId);
        result.ProjectsNeedingAttention[0].ReviewNote.Should().Contain("All tasks completed");
        result.ProjectsNeedingAttention[0].HasAllTasksCompleted.Should().BeTrue();
    }

    [Test]
    public async Task GetReviewSummaryAsync_IdentifiesProjectsWithAllTasksWaiting()
    {
        // Arrange
        var projectId = Guid.NewGuid();
        var waitingAction = CreateTestAction(status: ActionItemStatus.Waiting);
        var projectWithAllWaiting = new ProjectDto
        {
            Id = projectId,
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
        result.ProjectsNeedingAttention[0].Id.Should().Be(projectId);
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
            Id = Guid.NewGuid(),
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
        var overdueActionId = Guid.NewGuid();
        var overdueAction = new ActionItemDto
        {
            Id = overdueActionId,
            Title = "Overdue Action",
            Status = ActionItemStatus.Active,
            Deadline = DateTime.UtcNow.AddDays(-5) // Past deadline
        };

        var futureAction = new ActionItemDto
        {
            Id = Guid.NewGuid(),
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
        result.OverdueActions[0].Id.Should().Be(overdueActionId);
        result.OverdueActions[0].Title.Should().Be("Overdue Action");
    }

    [Test]
    public async Task GetReviewSummaryAsync_IdentifiesBlockedActions()
    {
        // Arrange
        var blockedActionId = Guid.NewGuid();
        var blockedAction = new ActionItemDto
        {
            Id = blockedActionId,
            Title = "Blocked Action",
            Status = ActionItemStatus.Active,
            IsBlocked = true
        };

        var unblockedAction = new ActionItemDto
        {
            Id = Guid.NewGuid(),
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
        result.BlockedActions[0].Id.Should().Be(blockedActionId);
        result.BlockedActions[0].Title.Should().Be("Blocked Action");
    }

    [Test]
    public async Task GetReviewSummaryAsync_ReturnsSomedayMaybeItemsDueForReview()
    {
        // Arrange
        var itemId = Guid.NewGuid();
        var itemDueForReview = new SomedayMaybeItemDto
        {
            Id = itemId,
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
        result.ItemsDueForReview[0].Id.Should().Be(itemId);
        result.ItemsDueForReview[0].Title.Should().Be("Item Due for Review");
    }

    [Test]
    public async Task GetReviewSummaryAsync_ReturnsLastReviewDate()
    {
        // Arrange
        var reviewLog1 = new ReviewLog
        {
            Id = Guid.NewGuid(),
            ReviewDate = DateTime.UtcNow.AddDays(-14),
            CreatedAt = DateTime.UtcNow.AddDays(-14)
        };

        var reviewLog2 = new ReviewLog
        {
            Id = Guid.NewGuid(),
            ReviewDate = DateTime.UtcNow.AddDays(-7),
            CreatedAt = DateTime.UtcNow.AddDays(-7)
        };

        Context.ReviewLogs.AddRange(reviewLog1, reviewLog2);
        await Context.SaveChangesAsync();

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
        var projectId1 = Guid.NewGuid();
        var projectWithoutNextAction = new ProjectDto
        {
            Id = projectId1,
            Title = "No Next Action",
            Status = ProjectStatus.Active,
            ActionItems = [],
            NextActions = []
        };

        var projectId2 = Guid.NewGuid();
        var nextAction = CreateTestAction(isNextAction: true);
        var projectWithNextAction = new ProjectDto
        {
            Id = projectId2,
            Title = "Has Next Action",
            Status = ProjectStatus.Active,
            ActionItems = [nextAction],
            NextActions = [nextAction]
        };

        var projectId3 = Guid.NewGuid();
        var onHoldProject = new ProjectDto
        {
            Id = projectId3,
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
        result.Should().Contain(p => p.Id == projectId1);
        result.Should().Contain(p => p.Id == projectId3);
        result.Should().NotContain(p => p.Id == projectId2);
    }

    [Test]
    public async Task MarkReviewCompleteAsync_CreatesReviewLog()
    {
        // Act
        await _service.MarkReviewCompleteAsync();

        // Assert
        using var assertContext = ContextFactory.CreateDbContext();
        var reviewLogs = await assertContext.ReviewLogs.ToListAsync();
        reviewLogs.Should().HaveCount(1);
        reviewLogs[0].ReviewDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }
}

