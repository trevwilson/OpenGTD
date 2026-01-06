using GTDApp.Features.Projects;

namespace GTDApp.Tests.Features.Projects;

/// <summary>
/// Unit tests for ProjectDto computed state properties.
/// </summary>
public class ProjectDtoComputedStateTests
{
    #region HasNoNextActions (NextActionCount == 0)

    [Test]
    public void HasNoNextActions_WithNoActions_ReturnsTrue()
    {
        // Empty project needs a next action created
        var dto = new ProjectDto { ActionItemCount = 0, NextActionCount = 0 };

        dto.HasNoNextActions.Should().BeTrue();
    }

    [Test]
    public void HasNoNextActions_WithDesignatedNextAction_ReturnsFalse()
    {
        var dto = new ProjectDto { ActionItemCount = 3, NextActionCount = 1 };

        dto.HasNoNextActions.Should().BeFalse();
    }

    [Test]
    public void HasNoNextActions_WithActionsButNoDesignatedNext_ReturnsTrue()
    {
        var dto = new ProjectDto { ActionItemCount = 3, NextActionCount = 0 };

        dto.HasNoNextActions.Should().BeTrue();
    }

    #endregion

    #region HasNoIncompleteActions (has actions, all done)

    [Test]
    public void HasNoIncompleteActions_WithNoActions_ReturnsFalse()
    {
        // Empty project doesn't count as "all done"
        var dto = new ProjectDto { ActionItemCount = 0 };

        dto.HasNoIncompleteActions.Should().BeFalse();
    }

    [Test]
    public void HasNoIncompleteActions_WithAllCompleted_ReturnsTrue()
    {
        var dto = new ProjectDto
        {
            ActionItemCount = 3,
            ActiveActionCount = 0,
            WaitingActionCount = 0,
            CompletedActionItemCount = 3
        };

        dto.HasNoIncompleteActions.Should().BeTrue();
    }

    [Test]
    public void HasNoIncompleteActions_WithActiveActions_ReturnsFalse()
    {
        var dto = new ProjectDto
        {
            ActionItemCount = 3,
            ActiveActionCount = 1,
            WaitingActionCount = 0,
            CompletedActionItemCount = 2
        };

        dto.HasNoIncompleteActions.Should().BeFalse();
    }

    [Test]
    public void HasNoIncompleteActions_WithWaitingActions_ReturnsFalse()
    {
        var dto = new ProjectDto
        {
            ActionItemCount = 3,
            ActiveActionCount = 0,
            WaitingActionCount = 1,
            CompletedActionItemCount = 2
        };

        dto.HasNoIncompleteActions.Should().BeFalse();
    }

    #endregion

    #region HasOnlyWaitingActions (all incomplete are waiting)

    [Test]
    public void HasOnlyWaitingActions_WithNoActions_ReturnsFalse()
    {
        var dto = new ProjectDto { ActionItemCount = 0, WaitingActionCount = 0 };

        dto.HasOnlyWaitingActions.Should().BeFalse();
    }

    [Test]
    public void HasOnlyWaitingActions_WithAllWaiting_ReturnsTrue()
    {
        var dto = new ProjectDto
        {
            ActionItemCount = 3,
            WaitingActionCount = 3,
            ActiveActionCount = 0,
            CompletedActionItemCount = 0
        };

        dto.HasOnlyWaitingActions.Should().BeTrue();
    }

    [Test]
    public void HasOnlyWaitingActions_WithSomeCompletedRestWaiting_ReturnsTrue()
    {
        // 3 total, 1 completed, 2 waiting = all incomplete are waiting
        var dto = new ProjectDto
        {
            ActionItemCount = 3,
            WaitingActionCount = 2,
            ActiveActionCount = 0,
            CompletedActionItemCount = 1
        };

        dto.HasOnlyWaitingActions.Should().BeTrue();
    }

    [Test]
    public void HasOnlyWaitingActions_WithMixedActiveAndWaiting_ReturnsFalse()
    {
        var dto = new ProjectDto
        {
            ActionItemCount = 3,
            WaitingActionCount = 2,
            ActiveActionCount = 1,
            CompletedActionItemCount = 0
        };

        dto.HasOnlyWaitingActions.Should().BeFalse();
    }

    [Test]
    public void HasOnlyWaitingActions_WithAllCompleted_ReturnsFalse()
    {
        var dto = new ProjectDto
        {
            ActionItemCount = 3,
            WaitingActionCount = 0,
            ActiveActionCount = 0,
            CompletedActionItemCount = 3
        };

        dto.HasOnlyWaitingActions.Should().BeFalse();
    }

    #endregion
}
