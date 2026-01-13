using OpenGTD.Features.Actions;
using OpenGTD.Features.Projects;

namespace OpenGTD.Tests.Features.Projects;

/// <summary>
/// Unit tests for Project computed state properties.
/// </summary>
public class ProjectComputedStateTests
{
    private static ActionItem CreateAction(ActionItemStatus status, bool isNextAction = false) =>
        new() { Status = status, IsNextAction = isNextAction };

    #region Computed Counts

    [Test]
    public void ActionItemCount_ReturnsCorrectCount()
    {
        var project = new Project
        {
            ActionItems = [CreateAction(ActionItemStatus.Active), CreateAction(ActionItemStatus.Waiting)]
        };

        project.ActionItemCount.Should().Be(2);
    }

    [Test]
    public void CompletedActionItemCount_ReturnsCorrectCount()
    {
        var project = new Project
        {
            ActionItems =
            [
                CreateAction(ActionItemStatus.Active),
                CreateAction(ActionItemStatus.Completed),
                CreateAction(ActionItemStatus.Completed)
            ]
        };

        project.CompletedActionItemCount.Should().Be(2);
    }

    [Test]
    public void NextActionCount_ReturnsCorrectCount()
    {
        var project = new Project
        {
            ActionItems =
            [
                CreateAction(ActionItemStatus.Active, isNextAction: true),
                CreateAction(ActionItemStatus.Active, isNextAction: true),
                CreateAction(ActionItemStatus.Active) // Not a next action
            ]
        };

        project.NextActionCount.Should().Be(2);
    }

    [Test]
    public void NextActionCount_ExcludesCompletedNextActions()
    {
        var project = new Project
        {
            ActionItems =
            [
                CreateAction(ActionItemStatus.Active, isNextAction: true),
                CreateAction(ActionItemStatus.Completed, isNextAction: true) // Completed, shouldn't count
            ]
        };

        project.NextActionCount.Should().Be(1);
    }

    [Test]
    public void ActiveActionCount_ReturnsCorrectCount()
    {
        var project = new Project
        {
            ActionItems =
            [
                CreateAction(ActionItemStatus.Active),
                CreateAction(ActionItemStatus.Active),
                CreateAction(ActionItemStatus.Waiting)
            ]
        };

        project.ActiveActionCount.Should().Be(2);
    }

    [Test]
    public void WaitingActionCount_ReturnsCorrectCount()
    {
        var project = new Project
        {
            ActionItems =
            [
                CreateAction(ActionItemStatus.Active),
                CreateAction(ActionItemStatus.Waiting),
                CreateAction(ActionItemStatus.Waiting)
            ]
        };

        project.WaitingActionCount.Should().Be(2);
    }

    #endregion

    #region HasNoNextActions (no designated next action)

    [Test]
    public void HasNoNextActions_WithNoActions_ReturnsTrue()
    {
        // Empty project needs a next action created
        var project = new Project { ActionItems = [] };

        project.HasNoNextActions.Should().BeTrue();
    }

    [Test]
    public void HasNoNextActions_WithDesignatedNextAction_ReturnsFalse()
    {
        var project = new Project
        {
            ActionItems =
            [
                CreateAction(ActionItemStatus.Active, isNextAction: true),
                CreateAction(ActionItemStatus.Active)
            ]
        };

        project.HasNoNextActions.Should().BeFalse();
    }

    [Test]
    public void HasNoNextActions_WithActionsButNoDesignatedNext_ReturnsTrue()
    {
        var project = new Project
        {
            ActionItems = [CreateAction(ActionItemStatus.Active), CreateAction(ActionItemStatus.Waiting)]
        };

        project.HasNoNextActions.Should().BeTrue();
    }

    [Test]
    public void HasNoNextActions_WithOnlyCompletedActions_ReturnsTrue()
    {
        var project = new Project
        {
            ActionItems = [CreateAction(ActionItemStatus.Completed)]
        };

        project.HasNoNextActions.Should().BeTrue();
    }

    #endregion

    #region HasNoIncompleteActions (has actions, all done)

    [Test]
    public void HasNoIncompleteActions_WithNoActions_ReturnsFalse()
    {
        // Empty project doesn't count as "all done"
        var project = new Project { ActionItems = [] };

        project.HasNoIncompleteActions.Should().BeFalse();
    }

    [Test]
    public void HasNoIncompleteActions_WithAllCompleted_ReturnsTrue()
    {
        var project = new Project
        {
            ActionItems = [CreateAction(ActionItemStatus.Completed), CreateAction(ActionItemStatus.Completed)]
        };

        project.HasNoIncompleteActions.Should().BeTrue();
    }

    [Test]
    public void HasNoIncompleteActions_WithAllCancelled_ReturnsTrue()
    {
        var project = new Project
        {
            ActionItems = [CreateAction(ActionItemStatus.Cancelled)]
        };

        project.HasNoIncompleteActions.Should().BeTrue();
    }

    [Test]
    public void HasNoIncompleteActions_WithMixedCompletedAndCancelled_ReturnsTrue()
    {
        var project = new Project
        {
            ActionItems = [CreateAction(ActionItemStatus.Completed), CreateAction(ActionItemStatus.Cancelled)]
        };

        project.HasNoIncompleteActions.Should().BeTrue();
    }

    [Test]
    public void HasNoIncompleteActions_WithActiveAction_ReturnsFalse()
    {
        var project = new Project
        {
            ActionItems = [CreateAction(ActionItemStatus.Active)]
        };

        project.HasNoIncompleteActions.Should().BeFalse();
    }

    [Test]
    public void HasNoIncompleteActions_WithWaitingAction_ReturnsFalse()
    {
        var project = new Project
        {
            ActionItems = [CreateAction(ActionItemStatus.Waiting)]
        };

        project.HasNoIncompleteActions.Should().BeFalse();
    }

    #endregion

    #region HasOnlyWaitingActions (all incomplete are Waiting)

    [Test]
    public void HasOnlyWaitingActions_WithNoActions_ReturnsFalse()
    {
        var project = new Project { ActionItems = [] };

        project.HasOnlyWaitingActions.Should().BeFalse();
    }

    [Test]
    public void HasOnlyWaitingActions_WithAllWaiting_ReturnsTrue()
    {
        var project = new Project
        {
            ActionItems = [CreateAction(ActionItemStatus.Waiting), CreateAction(ActionItemStatus.Waiting)]
        };

        project.HasOnlyWaitingActions.Should().BeTrue();
    }

    [Test]
    public void HasOnlyWaitingActions_WithSomeCompletedRestWaiting_ReturnsTrue()
    {
        // All incomplete actions are waiting, so this should be true
        var project = new Project
        {
            ActionItems =
            [
                CreateAction(ActionItemStatus.Completed),
                CreateAction(ActionItemStatus.Waiting),
                CreateAction(ActionItemStatus.Waiting)
            ]
        };

        project.HasOnlyWaitingActions.Should().BeTrue();
    }

    [Test]
    public void HasOnlyWaitingActions_WithActiveAction_ReturnsFalse()
    {
        var project = new Project
        {
            ActionItems = [CreateAction(ActionItemStatus.Active)]
        };

        project.HasOnlyWaitingActions.Should().BeFalse();
    }

    [Test]
    public void HasOnlyWaitingActions_WithMixedWaitingAndActive_ReturnsFalse()
    {
        var project = new Project
        {
            ActionItems =
            [
                CreateAction(ActionItemStatus.Waiting),
                CreateAction(ActionItemStatus.Active)
            ]
        };

        project.HasOnlyWaitingActions.Should().BeFalse();
    }

    [Test]
    public void HasOnlyWaitingActions_WithAllCompleted_ReturnsFalse()
    {
        // No incomplete actions means not "only waiting"
        var project = new Project
        {
            ActionItems = [CreateAction(ActionItemStatus.Completed)]
        };

        project.HasOnlyWaitingActions.Should().BeFalse();
    }

    #endregion
}
