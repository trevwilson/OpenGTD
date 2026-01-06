using GTDApp.Features.Actions;
using GTDApp.Features.Projects;

namespace GTDApp.Tests.Features.Projects;

/// <summary>
/// Unit tests for ProjectDetailDto computed state properties.
/// </summary>
public class ProjectDetailDtoComputedStateTests
{
    private static ActionItemDto CreateAction(ActionItemStatus status, bool isNextAction = false) =>
        new() { Status = status, IsNextAction = isNextAction };

    #region HasNoNextActions (no designated next action)

    [Test]
    public void HasNoNextActions_WithNoActions_ReturnsTrue()
    {
        // Empty project needs a next action created
        var dto = new ProjectDetailDto { ActionItems = [], NextActions = [] };

        dto.HasNoNextActions.Should().BeTrue();
    }

    [Test]
    public void HasNoNextActions_WithDesignatedNextAction_ReturnsFalse()
    {
        var nextAction = CreateAction(ActionItemStatus.Active, isNextAction: true);
        var dto = new ProjectDetailDto
        {
            ActionItems = [nextAction, CreateAction(ActionItemStatus.Active)],
            NextActions = [nextAction]
        };

        dto.HasNoNextActions.Should().BeFalse();
    }

    [Test]
    public void HasNoNextActions_WithActionsButNoDesignatedNext_ReturnsTrue()
    {
        var dto = new ProjectDetailDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Active), CreateAction(ActionItemStatus.Waiting)],
            NextActions = []
        };

        dto.HasNoNextActions.Should().BeTrue();
    }

    [Test]
    public void HasNoNextActions_WithOnlyCompletedActions_ReturnsTrue()
    {
        var dto = new ProjectDetailDto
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
        var dto = new ProjectDetailDto { ActionItems = [] };

        dto.HasNoIncompleteActions.Should().BeFalse();
    }

    [Test]
    public void HasNoIncompleteActions_WithAllCompleted_ReturnsTrue()
    {
        var dto = new ProjectDetailDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Completed), CreateAction(ActionItemStatus.Completed)]
        };

        dto.HasNoIncompleteActions.Should().BeTrue();
    }

    [Test]
    public void HasNoIncompleteActions_WithAllCancelled_ReturnsTrue()
    {
        var dto = new ProjectDetailDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Cancelled)]
        };

        dto.HasNoIncompleteActions.Should().BeTrue();
    }

    [Test]
    public void HasNoIncompleteActions_WithMixedCompletedAndCancelled_ReturnsTrue()
    {
        var dto = new ProjectDetailDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Completed), CreateAction(ActionItemStatus.Cancelled)]
        };

        dto.HasNoIncompleteActions.Should().BeTrue();
    }

    [Test]
    public void HasNoIncompleteActions_WithActiveAction_ReturnsFalse()
    {
        var dto = new ProjectDetailDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Active)]
        };

        dto.HasNoIncompleteActions.Should().BeFalse();
    }

    [Test]
    public void HasNoIncompleteActions_WithWaitingAction_ReturnsFalse()
    {
        var dto = new ProjectDetailDto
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
        var dto = new ProjectDetailDto { ActionItems = [] };

        dto.HasOnlyWaitingActions.Should().BeFalse();
    }

    [Test]
    public void HasOnlyWaitingActions_WithAllWaiting_ReturnsTrue()
    {
        var dto = new ProjectDetailDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Waiting), CreateAction(ActionItemStatus.Waiting)]
        };

        dto.HasOnlyWaitingActions.Should().BeTrue();
    }

    [Test]
    public void HasOnlyWaitingActions_WithSomeCompletedRestWaiting_ReturnsTrue()
    {
        // All incomplete actions are waiting, so this should be true
        var dto = new ProjectDetailDto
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
        var dto = new ProjectDetailDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Active)]
        };

        dto.HasOnlyWaitingActions.Should().BeFalse();
    }

    [Test]
    public void HasOnlyWaitingActions_WithMixedWaitingAndActive_ReturnsFalse()
    {
        var dto = new ProjectDetailDto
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
        var dto = new ProjectDetailDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Completed)]
        };

        dto.HasOnlyWaitingActions.Should().BeFalse();
    }

    #endregion
}
