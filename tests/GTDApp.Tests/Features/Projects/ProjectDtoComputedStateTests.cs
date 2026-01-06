using GTDApp.Features.Actions;
using GTDApp.Features.Projects;

namespace GTDApp.Tests.Features.Projects;

/// <summary>
/// Unit tests for ProjectDto computed state properties.
/// </summary>
public class ProjectDtoComputedStateTests
{
    private static ActionItemDto CreateAction(ActionItemStatus status, bool isNextAction = false) =>
        new() { Status = status, IsNextAction = isNextAction };

    #region Computed Counts

    [Test]
    public void ActionItemCount_ReturnsCorrectCount()
    {
        var dto = new ProjectDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Active), CreateAction(ActionItemStatus.Waiting)]
        };

        dto.ActionItemCount.Should().Be(2);
    }

    [Test]
    public void CompletedActionItemCount_ReturnsCorrectCount()
    {
        var dto = new ProjectDto
        {
            ActionItems =
            [
                CreateAction(ActionItemStatus.Active),
                CreateAction(ActionItemStatus.Completed),
                CreateAction(ActionItemStatus.Completed)
            ]
        };

        dto.CompletedActionItemCount.Should().Be(2);
    }

    [Test]
    public void NextActionCount_ReturnsCorrectCount()
    {
        var next1 = CreateAction(ActionItemStatus.Active, isNextAction: true);
        var next2 = CreateAction(ActionItemStatus.Active, isNextAction: true);
        var dto = new ProjectDto
        {
            ActionItems = [next1, next2, CreateAction(ActionItemStatus.Active)],
            NextActions = [next1, next2]
        };

        dto.NextActionCount.Should().Be(2);
    }

    [Test]
    public void ActiveActionCount_ReturnsCorrectCount()
    {
        var dto = new ProjectDto
        {
            ActionItems =
            [
                CreateAction(ActionItemStatus.Active),
                CreateAction(ActionItemStatus.Active),
                CreateAction(ActionItemStatus.Waiting)
            ]
        };

        dto.ActiveActionCount.Should().Be(2);
    }

    [Test]
    public void WaitingActionCount_ReturnsCorrectCount()
    {
        var dto = new ProjectDto
        {
            ActionItems =
            [
                CreateAction(ActionItemStatus.Active),
                CreateAction(ActionItemStatus.Waiting),
                CreateAction(ActionItemStatus.Waiting)
            ]
        };

        dto.WaitingActionCount.Should().Be(2);
    }

    #endregion

    #region HasNoNextActions (no designated next action)

    [Test]
    public void HasNoNextActions_WithNoActions_ReturnsTrue()
    {
        // Empty project needs a next action created
        var dto = new ProjectDto { ActionItems = [], NextActions = [] };

        dto.HasNoNextActions.Should().BeTrue();
    }

    [Test]
    public void HasNoNextActions_WithDesignatedNextAction_ReturnsFalse()
    {
        var nextAction = CreateAction(ActionItemStatus.Active, isNextAction: true);
        var dto = new ProjectDto
        {
            ActionItems = [nextAction, CreateAction(ActionItemStatus.Active)],
            NextActions = [nextAction]
        };

        dto.HasNoNextActions.Should().BeFalse();
    }

    [Test]
    public void HasNoNextActions_WithActionsButNoDesignatedNext_ReturnsTrue()
    {
        var dto = new ProjectDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Active), CreateAction(ActionItemStatus.Waiting)],
            NextActions = []
        };

        dto.HasNoNextActions.Should().BeTrue();
    }

    [Test]
    public void HasNoNextActions_WithOnlyCompletedActions_ReturnsTrue()
    {
        var dto = new ProjectDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Completed)],
            NextActions = []
        };

        dto.HasNoNextActions.Should().BeTrue();
    }

    #endregion

    #region HasNoIncompleteActions (has actions, all done)

    [Test]
    public void HasNoIncompleteActions_WithNoActions_ReturnsFalse()
    {
        // Empty project doesn't count as "all done"
        var dto = new ProjectDto { ActionItems = [] };

        dto.HasNoIncompleteActions.Should().BeFalse();
    }

    [Test]
    public void HasNoIncompleteActions_WithAllCompleted_ReturnsTrue()
    {
        var dto = new ProjectDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Completed), CreateAction(ActionItemStatus.Completed)]
        };

        dto.HasNoIncompleteActions.Should().BeTrue();
    }

    [Test]
    public void HasNoIncompleteActions_WithAllCancelled_ReturnsTrue()
    {
        var dto = new ProjectDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Cancelled)]
        };

        dto.HasNoIncompleteActions.Should().BeTrue();
    }

    [Test]
    public void HasNoIncompleteActions_WithMixedCompletedAndCancelled_ReturnsTrue()
    {
        var dto = new ProjectDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Completed), CreateAction(ActionItemStatus.Cancelled)]
        };

        dto.HasNoIncompleteActions.Should().BeTrue();
    }

    [Test]
    public void HasNoIncompleteActions_WithActiveAction_ReturnsFalse()
    {
        var dto = new ProjectDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Active)]
        };

        dto.HasNoIncompleteActions.Should().BeFalse();
    }

    [Test]
    public void HasNoIncompleteActions_WithWaitingAction_ReturnsFalse()
    {
        var dto = new ProjectDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Waiting)]
        };

        dto.HasNoIncompleteActions.Should().BeFalse();
    }

    #endregion

    #region HasOnlyWaitingActions (all incomplete are Waiting)

    [Test]
    public void HasOnlyWaitingActions_WithNoActions_ReturnsFalse()
    {
        var dto = new ProjectDto { ActionItems = [] };

        dto.HasOnlyWaitingActions.Should().BeFalse();
    }

    [Test]
    public void HasOnlyWaitingActions_WithAllWaiting_ReturnsTrue()
    {
        var dto = new ProjectDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Waiting), CreateAction(ActionItemStatus.Waiting)]
        };

        dto.HasOnlyWaitingActions.Should().BeTrue();
    }

    [Test]
    public void HasOnlyWaitingActions_WithSomeCompletedRestWaiting_ReturnsTrue()
    {
        // All incomplete actions are waiting, so this should be true
        var dto = new ProjectDto
        {
            ActionItems =
            [
                CreateAction(ActionItemStatus.Completed),
                CreateAction(ActionItemStatus.Waiting),
                CreateAction(ActionItemStatus.Waiting)
            ]
        };

        dto.HasOnlyWaitingActions.Should().BeTrue();
    }

    [Test]
    public void HasOnlyWaitingActions_WithActiveAction_ReturnsFalse()
    {
        var dto = new ProjectDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Active)]
        };

        dto.HasOnlyWaitingActions.Should().BeFalse();
    }

    [Test]
    public void HasOnlyWaitingActions_WithMixedWaitingAndActive_ReturnsFalse()
    {
        var dto = new ProjectDto
        {
            ActionItems =
            [
                CreateAction(ActionItemStatus.Waiting),
                CreateAction(ActionItemStatus.Active)
            ]
        };

        dto.HasOnlyWaitingActions.Should().BeFalse();
    }

    [Test]
    public void HasOnlyWaitingActions_WithAllCompleted_ReturnsFalse()
    {
        // No incomplete actions means not "only waiting"
        var dto = new ProjectDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Completed)]
        };

        dto.HasOnlyWaitingActions.Should().BeFalse();
    }

    #endregion
}
