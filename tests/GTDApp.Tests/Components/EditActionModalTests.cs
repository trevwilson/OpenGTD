using Bunit;
using FluentAssertions;
using GTDApp.Features.Actions;
using GTDApp.Features.Actions.UI;
using GTDApp.Features.Contexts;
using GTDApp.Shared;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for EditActionModal component.
/// Marked as slow due to xUnit v3 + IAsyncDisposable interaction:
/// - EditActionModal implements IAsyncDisposable for JS interop cleanup
/// - xUnit v3 waits for DisposeAsync to complete (v2 did not)
/// - BunitContext's async disposal adds ~1s overhead per test
/// See: https://github.com/xunit/xunit/issues/3140
/// </summary>
[Property("Category", "Slow")]
public class EditActionModalTests : GTDApp.Tests.Components.ComponentTestBase, System.IDisposable, System.IAsyncDisposable{
    [Test]
    public void EditActionModal_NotVisible_WhenShowIsFalse()
    {
        // Arrange & Act
        var cut = Render<EditActionModal>(p => p
            .Add(x => x.Show, false)
            .Add(x => x.ActionId, 1));

        // Assert - Modal should not render visible content
        // IrModal uses Show parameter to control visibility
        cut.Markup.Should().NotContain("Edit Action");
    }

    [Test]
    public async Task EditActionModal_LoadsAction_WhenShown()
    {
        // Arrange
        var action = CreateAction(
            id: 42,
            title: "Complete report",
            status: ActionItemStatus.Active
        );
        action.Description = "Finish quarterly report";
        action.Priority = Priority.High;

        var contexts = new List<ContextDto>
        {
            CreateContext(1, "Home"),
            CreateContext(2, "Work")
        };

        MockActionService
            .Setup(x => x.GetByIdAsync(42))
            .ReturnsAsync(action);

        MockContextService
            .Setup(x => x.GetActiveContextsAsync())
            .ReturnsAsync(contexts);

        MockActionService
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>());

        // Act
        var cut = Render<EditActionModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.ActionId, 42));

        cut.WaitForState(() => !cut.Markup.Contains("Loading action..."));

        // Assert - Title should be visible
        cut.Markup.Should().Contain("Edit Action");
        cut.Markup.Should().Contain("Complete report");
    }

    [Test]
    public async Task EditActionModal_ShowsLoadingState_WhenLoadingAction()
    {
        // Arrange - Create a task that never completes
        var loadingTcs = new TaskCompletionSource<ActionItemDto?>();
        MockActionService
            .Setup(x => x.GetByIdAsync(It.IsAny<int>()))
            .Returns(loadingTcs.Task);

        var contextsTask = new TaskCompletionSource<List<ContextDto>>();
        MockContextService
            .Setup(x => x.GetActiveContextsAsync())
            .Returns(contextsTask.Task);

        // Act
        var cut = Render<EditActionModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.ActionId, 1));

        // Assert - Should show loading state
        cut.Markup.Should().Contain("Loading action...");
    }

    [Test]
    public async Task EditActionModal_ShowsError_WhenActionNotFound()
    {
        // Arrange
        MockActionService
            .Setup(x => x.GetByIdAsync(999))
            .ReturnsAsync((ActionItemDto?)null);

        MockContextService
            .Setup(x => x.GetActiveContextsAsync())
            .ReturnsAsync(new List<ContextDto>());

        // Act
        var cut = Render<EditActionModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.ActionId, 999));

        cut.WaitForState(() => !cut.Markup.Contains("Loading action..."));

        // Assert - Should show error
        cut.Markup.Should().Contain("Action not found");
    }

    [Test]
    public async Task EditActionModal_DisplaysContextDropdown()
    {
        // Arrange
        var action = CreateAction(id: 1, title: "Test action");
        var contexts = new List<ContextDto>
        {
            CreateContext(1, "Home"),
            CreateContext(2, "Work"),
            CreateContext(3, "Phone")
        };

        MockActionService
            .Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(action);

        MockContextService
            .Setup(x => x.GetActiveContextsAsync())
            .ReturnsAsync(contexts);

        MockActionService
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>());

        // Act
        var cut = Render<EditActionModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.ActionId, 1));

        cut.WaitForState(() => !cut.Markup.Contains("Loading action..."));

        // Assert - Context dropdown should be visible with options
        cut.Markup.Should().Contain("Context");
        cut.Markup.Should().Contain("Home");
        cut.Markup.Should().Contain("Work");
        cut.Markup.Should().Contain("Phone");
    }

    [Test]
    public async Task EditActionModal_DisplaysPriorityDropdown()
    {
        // Arrange
        var action = CreateAction(id: 1, title: "Test action");

        MockActionService
            .Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(action);

        MockContextService
            .Setup(x => x.GetActiveContextsAsync())
            .ReturnsAsync(new List<ContextDto>());

        MockActionService
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>());

        // Act
        var cut = Render<EditActionModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.ActionId, 1));

        cut.WaitForState(() => !cut.Markup.Contains("Loading action..."));

        // Assert - Priority options should be visible
        cut.Markup.Should().Contain("Priority");
        cut.Markup.Should().Contain("Low");
        cut.Markup.Should().Contain("Normal");
        cut.Markup.Should().Contain("High");
        cut.Markup.Should().Contain("Urgent");
    }

    [Test]
    public async Task EditActionModal_DisplaysEnergyDropdown()
    {
        // Arrange
        var action = CreateAction(id: 1, title: "Test action");

        MockActionService
            .Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(action);

        MockContextService
            .Setup(x => x.GetActiveContextsAsync())
            .ReturnsAsync(new List<ContextDto>());

        MockActionService
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>());

        // Act
        var cut = Render<EditActionModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.ActionId, 1));

        cut.WaitForState(() => !cut.Markup.Contains("Loading action..."));

        // Assert - Energy options should be visible
        cut.Markup.Should().Contain("Energy");
        cut.Markup.Should().Contain("Low");
        cut.Markup.Should().Contain("Medium");
        cut.Markup.Should().Contain("High");
    }

    [Test]
    public async Task EditActionModal_DisplaysNextActionCheckbox()
    {
        // Arrange
        var action = CreateAction(id: 1, title: "Test action", isNextAction: true);

        MockActionService
            .Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(action);

        MockContextService
            .Setup(x => x.GetActiveContextsAsync())
            .ReturnsAsync(new List<ContextDto>());

        MockActionService
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>());

        // Act
        var cut = Render<EditActionModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.ActionId, 1));

        cut.WaitForState(() => !cut.Markup.Contains("Loading action..."));

        // Assert - Next Action checkbox should be visible
        cut.Markup.Should().Contain("Next Action");
    }

    [Test]
    public async Task EditActionModal_DisplaysDependenciesSection()
    {
        // Arrange
        var action = CreateAction(id: 1, title: "Test action");

        MockActionService
            .Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(action);

        MockContextService
            .Setup(x => x.GetActiveContextsAsync())
            .ReturnsAsync(new List<ContextDto>());

        MockActionService
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>());

        // Act
        var cut = Render<EditActionModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.ActionId, 1));

        cut.WaitForState(() => !cut.Markup.Contains("Loading action..."));

        // Assert - Dependencies section should be visible
        cut.Markup.Should().Contain("Dependencies");
        cut.Markup.Should().Contain("Prerequisites");
        cut.Markup.Should().Contain("Dependents");
    }

    [Test]
    public async Task EditActionModal_ShowsBlockedBadge_WhenActionIsBlocked()
    {
        // Arrange
        var action = CreateAction(id: 1, title: "Blocked action");
        action.IsBlocked = true;

        MockActionService
            .Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(action);

        MockContextService
            .Setup(x => x.GetActiveContextsAsync())
            .ReturnsAsync(new List<ContextDto>());

        MockActionService
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>());

        // Act
        var cut = Render<EditActionModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.ActionId, 1));

        cut.WaitForState(() => !cut.Markup.Contains("Loading action..."));

        // Assert - Blocked badge should be visible
        cut.Markup.Should().Contain("Blocked by incomplete prerequisites");
    }

    [Test]
    public async Task EditActionModal_DisplaysPrerequisites_WhenPresent()
    {
        // Arrange
        var action = CreateAction(id: 1, title: "Dependent action");
        action.Prerequisites = new List<TaskDependencyDto>
        {
            new TaskDependencyDto
            {
                PrerequisiteTaskId = 10,
                PrerequisiteTaskTitle = "First do this"
            }
        };

        MockActionService
            .Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(action);

        // Setup to return the prerequisite's status
        MockActionService
            .Setup(x => x.GetByIdAsync(10))
            .ReturnsAsync(CreateAction(id: 10, title: "First do this", status: ActionItemStatus.Active));

        MockContextService
            .Setup(x => x.GetActiveContextsAsync())
            .ReturnsAsync(new List<ContextDto>());

        MockActionService
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>());

        // Act
        var cut = Render<EditActionModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.ActionId, 1));

        cut.WaitForState(() => !cut.Markup.Contains("Loading action..."));

        // Assert - Prerequisite should be visible
        cut.Markup.Should().Contain("First do this");
    }

    [Test]
    public async Task EditActionModal_ShowsSaveButton()
    {
        // Arrange
        var action = CreateAction(id: 1, title: "Test action");

        MockActionService
            .Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(action);

        MockContextService
            .Setup(x => x.GetActiveContextsAsync())
            .ReturnsAsync(new List<ContextDto>());

        MockActionService
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>());

        // Act
        var cut = Render<EditActionModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.ActionId, 1));

        cut.WaitForState(() => !cut.Markup.Contains("Loading action..."));

        // Assert - Save and Cancel buttons should be visible
        cut.Markup.Should().Contain("Save Changes");
        cut.Markup.Should().Contain("Cancel");
    }

    [Test]
    public async Task EditActionModal_ShowsKeyboardShortcutHint()
    {
        // Arrange
        var action = CreateAction(id: 1, title: "Test action");

        MockActionService
            .Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(action);

        MockContextService
            .Setup(x => x.GetActiveContextsAsync())
            .ReturnsAsync(new List<ContextDto>());

        MockActionService
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>());

        // Act
        var cut = Render<EditActionModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.ActionId, 1));

        cut.WaitForState(() => !cut.Markup.Contains("Loading action..."));

        // Assert - Keyboard shortcut hint should be visible
        cut.Markup.Should().Contain("Ctrl");
        cut.Markup.Should().Contain("to save");
    }
}