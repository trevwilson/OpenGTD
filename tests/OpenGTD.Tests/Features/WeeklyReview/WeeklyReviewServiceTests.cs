using OpenGTD.Features.Actions;
using OpenGTD.Features.Inbox;
using OpenGTD.Features.Projects;
using OpenGTD.Features.SomedayMaybe;
using OpenGTD.Features.WeeklyReview;
using OpenGTD.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace OpenGTD.Tests.Features.WeeklyReview;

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
            Context,
            _inboxServiceMock.Object,
            _projectServiceMock.Object,
            _actionServiceMock.Object,
            _somedayMaybeServiceMock.Object,
            _loggerMock.Object);
    }

    private static Project CreateTestProject(string title, ProjectStatus status = ProjectStatus.Active)
    {
        var project = new Project
        {
            Id = Guid.NewGuid(),
            Title = title,
            Status = status,
            CreatedAt = DateTime.UtcNow
        };
        return project;
    }

    private static ActionItem CreateTestAction(
        string title,
        ActionItemStatus status = ActionItemStatus.Active,
        bool isNextAction = false,
        bool isBlocked = false,
        DateTime? deadline = null)
    {
        var action = new ActionItem
        {
            Id = Guid.NewGuid(),
            Title = title,
            Status = status,
            IsNextAction = isNextAction,
            Deadline = deadline,
            CreatedAt = DateTime.UtcNow
        };
        // Note: IsBlocked is computed from Prerequisites, but for mocked data we set it up
        // by ensuring Prerequisites collection reflects the blocked state
        if (isBlocked)
        {
            // Add an incomplete prerequisite to make IsBlocked return true
            var prereq = new ActionItem { Id = Guid.NewGuid(), Title = "Prereq", Status = ActionItemStatus.Active };
            action.Prerequisites = new List<OpenGTD.Features.Actions.Dependencies.TaskDependency>
            {
                new() { PrerequisiteTask = prereq, PrerequisiteTaskId = prereq.Id }
            };
        }
        return action;
    }

    [Test]
    public async Task GetReviewSummaryAsync_ReturnsCorrectInboxCount()
    {
        // Arrange
        _inboxServiceMock
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(5);

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<Project>());

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<Project>());

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItem>());

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItem>());

        // Act
        var result = await _service.GetReviewSummaryAsync();

        // Assert
        result.UnprocessedInboxCount.Should().Be(5);
    }

    [Test]
    public async Task GetReviewSummaryAsync_IdentifiesProjectsWithoutNextActions()
    {
        // Arrange
        var projectWithoutNextAction = CreateTestProject("Project Without Next Action");
        // Add an action that is NOT a next action (so project has incomplete work but no next action)
        projectWithoutNextAction.ActionItems = new List<ActionItem>
        {
            CreateTestAction("Regular Action", isNextAction: false)
        };

        var projectWithNextAction = CreateTestProject("Project With Next Action");
        projectWithNextAction.ActionItems = new List<ActionItem>
        {
            CreateTestAction("Next Action", isNextAction: true)
        };

        _inboxServiceMock
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(0);

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<Project> { projectWithoutNextAction, projectWithNextAction });

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<Project>());

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItem>());

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItem>());

        // Act
        var result = await _service.GetReviewSummaryAsync();

        // Assert
        result.ProjectsNeedingAttention.Should().HaveCount(1);
        result.ProjectsNeedingAttention[0].Id.Should().Be(projectWithoutNextAction.Id);
        result.ProjectsNeedingAttention[0].ReviewNote.Should().Contain("No next actions");
        result.ActiveProjectsWithoutNextActions.Should().Be(1);
    }

    [Test]
    public async Task GetReviewSummaryAsync_IdentifiesProjectsOnHold()
    {
        // Arrange
        var onHoldProject = CreateTestProject("On Hold Project", ProjectStatus.OnHold);

        _inboxServiceMock
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(0);

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<Project>());

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<Project> { onHoldProject });

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItem>());

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItem>());

        // Act
        var result = await _service.GetReviewSummaryAsync();

        // Assert
        result.ProjectsNeedingAttention.Should().HaveCount(1);
        result.ProjectsNeedingAttention[0].Id.Should().Be(onHoldProject.Id);
        result.ProjectsNeedingAttention[0].Status.Should().Be(ProjectStatus.OnHold);
        result.ProjectsNeedingAttention[0].ReviewNote.Should().Contain("on hold");
    }

    [Test]
    public async Task GetReviewSummaryAsync_IdentifiesProjectsWithAllTasksCompleted()
    {
        // Arrange
        var projectWithAllCompleted = CreateTestProject("All Done Project");
        projectWithAllCompleted.ActionItems = new List<ActionItem>
        {
            CreateTestAction("Completed Action", ActionItemStatus.Completed)
        };

        _inboxServiceMock
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(0);

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<Project> { projectWithAllCompleted });

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<Project>());

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItem>());

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItem>());

        // Act
        var result = await _service.GetReviewSummaryAsync();

        // Assert
        result.ProjectsNeedingAttention.Should().HaveCount(1);
        result.ProjectsNeedingAttention[0].Id.Should().Be(projectWithAllCompleted.Id);
        result.ProjectsNeedingAttention[0].ReviewNote.Should().Contain("All tasks completed");
        result.ProjectsNeedingAttention[0].HasAllTasksCompleted.Should().BeTrue();
    }

    [Test]
    public async Task GetReviewSummaryAsync_IdentifiesProjectsWithAllTasksWaiting()
    {
        // Arrange
        var projectWithAllWaiting = CreateTestProject("All Waiting Project");
        projectWithAllWaiting.ActionItems = new List<ActionItem>
        {
            CreateTestAction("Waiting Action", ActionItemStatus.Waiting)
        };

        _inboxServiceMock
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(0);

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<Project> { projectWithAllWaiting });

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<Project>());

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItem>());

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItem>());

        // Act
        var result = await _service.GetReviewSummaryAsync();

        // Assert
        result.ProjectsNeedingAttention.Should().HaveCount(1);
        result.ProjectsNeedingAttention[0].Id.Should().Be(projectWithAllWaiting.Id);
        result.ProjectsNeedingAttention[0].ReviewNote.Should().Contain("All tasks waiting");
        result.ProjectsNeedingAttention[0].HasOnlyWaitingTasks.Should().BeTrue();
    }

    [Test]
    public async Task GetReviewSummaryAsync_IdentifiesProjectsApproachingDeadline()
    {
        // Arrange
        var projectApproachingDeadline = CreateTestProject("Project Approaching Deadline");
        projectApproachingDeadline.Deadline = DateTime.UtcNow.AddDays(5); // Within 7 days
        // Add a next action so it doesn't trigger "no next actions"
        projectApproachingDeadline.ActionItems = new List<ActionItem>
        {
            CreateTestAction("Next Action", isNextAction: true)
        };

        _inboxServiceMock
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(0);

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<Project> { projectApproachingDeadline });

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<Project>());

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItem>());

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItem>());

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
        var overdueAction = CreateTestAction("Overdue Action", deadline: DateTime.UtcNow.AddDays(-5));
        var futureAction = CreateTestAction("Future Action", deadline: DateTime.UtcNow.AddDays(5));

        _inboxServiceMock
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(0);

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<Project>());

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<Project>());

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItem> { overdueAction, futureAction });

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItem>());

        // Act
        var result = await _service.GetReviewSummaryAsync();

        // Assert
        result.OverdueActions.Should().HaveCount(1);
        result.OverdueActions[0].Id.Should().Be(overdueAction.Id);
        result.OverdueActions[0].Title.Should().Be("Overdue Action");
    }

    [Test]
    public async Task GetReviewSummaryAsync_IdentifiesBlockedActions()
    {
        // Arrange
        var blockedAction = CreateTestAction("Blocked Action", isBlocked: true);
        var unblockedAction = CreateTestAction("Unblocked Action", isBlocked: false);

        _inboxServiceMock
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(0);

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<Project>());

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<Project>());

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItem> { blockedAction, unblockedAction });

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItem>());

        // Act
        var result = await _service.GetReviewSummaryAsync();

        // Assert
        result.BlockedActions.Should().HaveCount(1);
        result.BlockedActions[0].Id.Should().Be(blockedAction.Id);
        result.BlockedActions[0].Title.Should().Be("Blocked Action");
    }

    [Test]
    public async Task GetReviewSummaryAsync_ReturnsSomedayMaybeItemsDueForReview()
    {
        // Arrange
        var itemDueForReview = new SomedayMaybeItem
        {
            Id = Guid.NewGuid(),
            Title = "Item Due for Review",
            ReviewDate = DateTime.UtcNow.AddDays(-1)
        };

        _inboxServiceMock
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(0);

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<Project>());

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<Project>());

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItem>());

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItem> { itemDueForReview });

        // Act
        var result = await _service.GetReviewSummaryAsync();

        // Assert
        result.ItemsDueForReview.Should().HaveCount(1);
        result.ItemsDueForReview[0].Id.Should().Be(itemDueForReview.Id);
        result.ItemsDueForReview[0].Title.Should().Be("Item Due for Review");
    }

    [Test]
    public async Task GetReviewSummaryAsync_ReturnsLastReviewDate()
    {
        // Arrange - add review logs to actual database (not mocked)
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
            .ReturnsAsync(new List<Project>());

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<Project>());

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItem>());

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItem>());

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
            .ReturnsAsync(new List<Project>());

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<Project>());

        _actionServiceMock
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItem>());

        _somedayMaybeServiceMock
            .Setup(x => x.GetItemsDueForReviewAsync())
            .ReturnsAsync(new List<SomedayMaybeItem>());

        // Act
        var result = await _service.GetReviewSummaryAsync();

        // Assert
        result.LastReviewDate.Should().BeNull();
    }

    [Test]
    public async Task GetProjectsNeedingAttentionAsync_ReturnsOnlyProjectsNeedingAttention()
    {
        // Arrange
        var projectWithoutNextAction = CreateTestProject("No Next Action");
        projectWithoutNextAction.ActionItems = new List<ActionItem>
        {
            CreateTestAction("Regular Action", isNextAction: false)
        };

        var projectWithNextAction = CreateTestProject("Has Next Action");
        projectWithNextAction.ActionItems = new List<ActionItem>
        {
            CreateTestAction("Next Action", isNextAction: true)
        };

        var onHoldProject = CreateTestProject("On Hold", ProjectStatus.OnHold);

        _projectServiceMock
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<Project> { projectWithoutNextAction, projectWithNextAction });

        _projectServiceMock
            .Setup(x => x.GetAllProjectsAsync(ProjectStatus.OnHold))
            .ReturnsAsync(new List<Project> { onHoldProject });

        // Act
        var result = await _service.GetProjectsNeedingAttentionAsync();

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(p => p.Id == projectWithoutNextAction.Id);
        result.Should().Contain(p => p.Id == onHoldProject.Id);
        result.Should().NotContain(p => p.Id == projectWithNextAction.Id);
    }

    [Test]
    public async Task MarkReviewCompleteAsync_CreatesReviewLog()
    {
        // Act
        await _service.MarkReviewCompleteAsync();

        // Assert
        var reviewLogs = await Context.ReviewLogs.ToListAsync();
        reviewLogs.Should().HaveCount(1);
        reviewLogs[0].ReviewDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }
}
