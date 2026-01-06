using GTDApp.Features.Actions;
using GTDApp.Features.Projects;

namespace GTDApp.Tests.Features.Projects;

/// <summary>
/// Unit tests for ProjectDetailDto computed state properties.
/// </summary>
public class ProjectDetailDtoComputedStateTests
{
    private static ActionItemDto CreateAction(ActionItemStatus status) => new() { Status = status };

    #region HasNoNextActions

    [Test]
    public void HasNoNextActions_WithNoActions_ReturnsFalse()
    {
        var dto = new ProjectDetailDto { ActionItems = [] };

        dto.HasNoNextActions.Should().BeFalse();
    }

    [Test]
    public void HasNoNextActions_WithActiveAction_ReturnsFalse()
    {
        var dto = new ProjectDetailDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Active)]
        };

        dto.HasNoNextActions.Should().BeFalse();
    }

    [Test]
    public void HasNoNextActions_WithOnlyWaitingActions_ReturnsTrue()
    {
        var dto = new ProjectDetailDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Waiting), CreateAction(ActionItemStatus.Waiting)]
        };

        dto.HasNoNextActions.Should().BeTrue();
    }

    [Test]
    public void HasNoNextActions_WithOnlyCompletedActions_ReturnsTrue()
    {
        var dto = new ProjectDetailDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Completed)]
        };

        dto.HasNoNextActions.Should().BeTrue();
    }

    [Test]
    public void HasNoNextActions_WithMixedButNoActive_ReturnsTrue()
    {
        var dto = new ProjectDetailDto
        {
            ActionItems =
            [
                CreateAction(ActionItemStatus.Waiting),
                CreateAction(ActionItemStatus.Completed),
                CreateAction(ActionItemStatus.Cancelled)
            ]
        };

        dto.HasNoNextActions.Should().BeTrue();
    }

    [Test]
    public void HasNoNextActions_WithMixedIncludingActive_ReturnsFalse()
    {
        var dto = new ProjectDetailDto
        {
            ActionItems =
            [
                CreateAction(ActionItemStatus.Active),
                CreateAction(ActionItemStatus.Waiting),
                CreateAction(ActionItemStatus.Completed)
            ]
        };

        dto.HasNoNextActions.Should().BeFalse();
    }

    #endregion

    #region HasNoIncompleteActions

    [Test]
    public void HasNoIncompleteActions_WithNoActions_ReturnsTrue()
    {
        var dto = new ProjectDetailDto { ActionItems = [] };

        dto.HasNoIncompleteActions.Should().BeTrue();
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

    [Test]
    public void HasNoIncompleteActions_WithMixedIncludingIncomplete_ReturnsFalse()
    {
        var dto = new ProjectDetailDto
        {
            ActionItems =
            [
                CreateAction(ActionItemStatus.Completed),
                CreateAction(ActionItemStatus.Active)
            ]
        };

        dto.HasNoIncompleteActions.Should().BeFalse();
    }

    #endregion

    #region HasOnlyWaitingActions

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
    public void HasOnlyWaitingActions_WithSingleWaiting_ReturnsTrue()
    {
        var dto = new ProjectDetailDto
        {
            ActionItems = [CreateAction(ActionItemStatus.Waiting)]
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
    public void HasOnlyWaitingActions_WithMixedWaitingAndCompleted_ReturnsFalse()
    {
        var dto = new ProjectDetailDto
        {
            ActionItems =
            [
                CreateAction(ActionItemStatus.Waiting),
                CreateAction(ActionItemStatus.Completed)
            ]
        };

        dto.HasOnlyWaitingActions.Should().BeFalse();
    }

    #endregion
}
