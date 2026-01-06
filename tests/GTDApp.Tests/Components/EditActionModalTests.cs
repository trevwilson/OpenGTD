using Bunit;
using GTDApp.Features.Actions;
using GTDApp.Features.Actions.UI;
using GTDApp.Features.Contexts;
using GTDApp.Shared;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for EditActionModal component.
/// </summary>
public class EditActionModalTests : ComponentTestBase
{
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

        // Assert - Context rich select should be visible (IrRichSelect only shows options when opened)
        cut.Markup.Should().Contain("Context");
        cut.Markup.Should().Contain("ir-rich-select");
        cut.Markup.Should().Contain("Alt+C"); // Keyboard shortcut hint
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

        // Assert - Priority rich select should be visible (IrRichSelect only shows options when opened)
        cut.Markup.Should().Contain("Priority");
        cut.Markup.Should().Contain("ir-rich-select");
        cut.Markup.Should().Contain("Alt+I"); // Keyboard shortcut hint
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

        // Assert - Energy rich select should be visible (IrRichSelect only shows options when opened)
        cut.Markup.Should().Contain("Energy");
        cut.Markup.Should().Contain("ir-rich-select");
        cut.Markup.Should().Contain("Alt+E"); // Keyboard shortcut hint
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

        // Assert - Keyboard shortcut hint should be visible (Alt+Enter save, ? help)
        cut.Markup.Should().Contain("Alt");
        cut.Markup.Should().Contain("save");
    }

    // === Save Functionality Tests ===

    [Test]
    public async Task EditActionModal_SaveButton_CallsUpdateAsync()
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

        MockActionService
            .Setup(x => x.UpdateAsync(1, It.IsAny<ActionItemDto>()))
            .ReturnsAsync(action);

        var onSavedCalled = false;
        var cut = Render<EditActionModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.ActionId, 1)
            .Add(x => x.OnSaved, EventCallback.Factory.Create(this, () => onSavedCalled = true)));

        cut.WaitForState(() => !cut.Markup.Contains("Loading action..."));

        // Act - Click Save button
        var saveButton = cut.Find("button:contains('Save Changes')");
        await saveButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert
        MockActionService.Verify(x => x.UpdateAsync(1, It.IsAny<ActionItemDto>()), Times.Once);
        onSavedCalled.Should().BeTrue();
    }

    [Test]
    public async Task EditActionModal_ValidationError_DisplaysFieldError()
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

        // Setup UpdateAsync to throw ValidationException
        var validationFailures = new List<FluentValidation.Results.ValidationFailure>
        {
            new FluentValidation.Results.ValidationFailure("Title", "Title cannot be empty")
        };
        MockActionService
            .Setup(x => x.UpdateAsync(1, It.IsAny<ActionItemDto>()))
            .ThrowsAsync(new FluentValidation.ValidationException(validationFailures));

        var cut = Render<EditActionModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.ActionId, 1));

        cut.WaitForState(() => !cut.Markup.Contains("Loading action..."));

        // Act - Click Save button
        var saveButton = cut.Find("button:contains('Save Changes')");
        await saveButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Wait for error to appear
        cut.WaitForState(() => cut.Markup.Contains("Title cannot be empty"));

        // Assert
        cut.Markup.Should().Contain("Title cannot be empty");
    }

    [Test]
    public async Task EditActionModal_SaveError_DisplaysErrorMessage()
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

        MockActionService
            .Setup(x => x.UpdateAsync(1, It.IsAny<ActionItemDto>()))
            .ThrowsAsync(new Exception("Database connection failed"));

        var cut = Render<EditActionModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.ActionId, 1));

        cut.WaitForState(() => !cut.Markup.Contains("Loading action..."));

        // Act - Click Save button
        var saveButton = cut.Find("button:contains('Save Changes')");
        await saveButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Wait for error to appear
        cut.WaitForState(() => cut.Markup.Contains("Error saving action"));

        // Assert
        cut.Markup.Should().Contain("Error saving action");
        cut.Markup.Should().Contain("Database connection failed");
    }

    [Test]
    public void EditActionModal_CancelButtonIsPresent()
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

        var cut = Render<EditActionModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.ActionId, 1));

        cut.WaitForState(() => !cut.Markup.Contains("Loading action..."));

        // Assert - Cancel button should be present and enabled
        var cancelButton = cut.Find("button:contains('Cancel')");
        cancelButton.Should().NotBeNull();
        cancelButton.HasAttribute("disabled").Should().BeFalse();
    }

    [Test]
    public void EditActionModal_ShowsNoPrerequisitesMessage_WhenNone()
    {
        // Arrange
        var action = CreateAction(id: 1, title: "Independent task");
        action.Prerequisites = new List<TaskDependencyDto>(); // Empty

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

        // Assert
        cut.Markup.Should().Contain("No prerequisites");
        cut.Markup.Should().Contain("can be started immediately");
    }

    [Test]
    public void EditActionModal_ShowsNoDependentsMessage_WhenNone()
    {
        // Arrange
        var action = CreateAction(id: 1, title: "No dependents");
        action.Dependents = new List<TaskDependencyDto>(); // Empty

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

        // Assert
        cut.Markup.Should().Contain("No tasks depend on this one");
    }

    [Test]
    public void EditActionModal_ShowsDependentsList_WhenPresent()
    {
        // Arrange
        var action = CreateAction(id: 1, title: "Blocking task");
        action.Dependents = new List<TaskDependencyDto>
        {
            new TaskDependencyDto { DependentTaskId = 2, DependentTaskTitle = "Waiting task" }
        };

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

        // Assert
        cut.Markup.Should().Contain("Waiting task");
        cut.Markup.Should().Contain("must be completed before");
    }

    [Test]
    public async Task EditActionModal_AddPrerequisiteButton_OpensModal()
    {
        // Arrange
        var action = CreateAction(id: 1, title: "Task");

        MockActionService
            .Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(action);

        MockContextService
            .Setup(x => x.GetActiveContextsAsync())
            .ReturnsAsync(new List<ContextDto>());

        MockActionService
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>
            {
                CreateAction(id: 2, title: "Available task 1"),
                CreateAction(id: 3, title: "Available task 2")
            });

        var cut = Render<EditActionModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.ActionId, 1));

        cut.WaitForState(() => !cut.Markup.Contains("Loading action..."));

        // Act - Click Add button
        var addButton = cut.Find("button:contains('+ Add')");
        await addButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert - Add Prerequisite modal should appear
        cut.Markup.Should().Contain("Add Prerequisite");
        cut.Markup.Should().Contain("Select a task");
        cut.Markup.Should().Contain("Available task 1");
        cut.Markup.Should().Contain("Available task 2");
    }

    [Test]
    public async Task EditActionModal_AddPrerequisiteModal_ShowsAvailableTasks()
    {
        // Arrange
        var action = CreateAction(id: 1, title: "Task");

        MockActionService
            .Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(action);

        MockContextService
            .Setup(x => x.GetActiveContextsAsync())
            .ReturnsAsync(new List<ContextDto>());

        MockActionService
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>
            {
                CreateAction(id: 2, title: "Prerequisite task"),
                CreateAction(id: 3, title: "Another task")
            });

        var cut = Render<EditActionModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.ActionId, 1));

        cut.WaitForState(() => !cut.Markup.Contains("Loading action..."));

        // Open Add Prerequisite modal
        var addButton = cut.Find("button:contains('+ Add')");
        await addButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        cut.WaitForState(() => cut.Markup.Contains("Add Prerequisite"));

        // Assert - Available tasks should be in the dropdown
        cut.Markup.Should().Contain("Prerequisite task");
        cut.Markup.Should().Contain("Another task");

        // Add Prerequisite button should exist but be disabled without selection
        var addPrereqButton = cut.FindAll("button:contains('Add Prerequisite')")[^1];
        addPrereqButton.HasAttribute("disabled").Should().BeTrue();
    }

    [Test]
    public async Task EditActionModal_RemovePrerequisite_CallsRemoveDependencyAsync()
    {
        // Arrange
        var action = CreateAction(id: 1, title: "Dependent task");
        action.Prerequisites = new List<TaskDependencyDto>
        {
            new TaskDependencyDto { PrerequisiteTaskId = 5, PrerequisiteTaskTitle = "Prereq task" }
        };

        MockActionService
            .Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(action);

        MockActionService
            .Setup(x => x.GetByIdAsync(5))
            .ReturnsAsync(CreateAction(id: 5, title: "Prereq task", status: ActionItemStatus.Active));

        MockContextService
            .Setup(x => x.GetActiveContextsAsync())
            .ReturnsAsync(new List<ContextDto>());

        MockActionService
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>());

        MockActionService
            .Setup(x => x.RemoveDependencyAsync(1, 5))
            .Returns(Task.CompletedTask);

        var cut = Render<EditActionModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.ActionId, 1));

        cut.WaitForState(() => cut.Markup.Contains("Prereq task"));

        // Act - Click the remove button (×)
        var removeButton = cut.Find("button:contains('×')");
        await removeButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert
        MockActionService.Verify(x => x.RemoveDependencyAsync(1, 5), Times.Once);
    }

    [Test]
    public void EditActionModal_LoadError_DisplaysErrorMessage()
    {
        // Arrange
        MockActionService
            .Setup(x => x.GetByIdAsync(1))
            .ThrowsAsync(new Exception("Network error"));

        MockContextService
            .Setup(x => x.GetActiveContextsAsync())
            .ReturnsAsync(new List<ContextDto>());

        // Act
        var cut = Render<EditActionModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.ActionId, 1));

        cut.WaitForState(() => cut.Markup.Contains("Error loading action"));

        // Assert
        cut.Markup.Should().Contain("Error loading action");
        cut.Markup.Should().Contain("Network error");
    }

    [Test]
    public void EditActionModal_DisplaysDateFields()
    {
        // Arrange
        var action = CreateAction(id: 1, title: "Task with dates");
        action.StartDate = DateTime.Today;
        action.DueDate = DateTime.Today.AddDays(7);
        action.Deadline = DateTime.Today.AddDays(14);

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

        // Assert - Date fields should be visible (IrDatePicker components)
        cut.Markup.Should().Contain("Start");
        cut.Markup.Should().Contain("Due");
        cut.Markup.Should().Contain("Deadline");
        cut.FindAll(".ir-date-picker").Should().HaveCount(3);
    }

    [Test]
    public void EditActionModal_DisplaysTimeEstimateField()
    {
        // Arrange
        var action = CreateAction(id: 1, title: "Task with time");
        action.EstimatedMinutes = 30;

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

        // Assert - Time rich select should be visible (IrRichSelect replaces number input)
        cut.Markup.Should().Contain("Time");
        cut.Markup.Should().Contain("ir-rich-select");
        cut.Markup.Should().Contain("Alt+T"); // Keyboard shortcut hint
    }
}