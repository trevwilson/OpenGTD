using Bunit;
using FluentAssertions;
using GTDApp.Features.Inbox;
using GTDApp.Features.Processing;
using GTDApp.Features.Processing.UI;

namespace GTDApp.Tests.Components;

public class ProcessPageTests : ComponentTestBase
{
    [Test]
    public void ProcessPage_ShowsLoadingIndicator_WhenInitiallyLoading()
    {
        // Arrange - Create a task that never completes to simulate loading
        var loadingTcs = new TaskCompletionSource<InboxItemDto?>();
        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .Returns(loadingTcs.Task);

        // Act
        var cut = Render<ProcessPage>();

        // Assert - Should show loading state
        cut.Markup.Should().Contain("Loading inbox items...");
    }

    [Test]
    public void ProcessPage_ShowsEmptyState_WhenNoItemsToProcess()
    {
        // Arrange - No items to process
        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync((InboxItemDto?)null);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(0);

        // Act
        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("Inbox Zero!"));

        // Assert - Should show empty/completed state
        cut.Markup.Should().Contain("Inbox Zero!");
        cut.Markup.Should().Contain("All items have been processed");
        cut.Markup.Should().Contain("Back to Inbox");
    }

    [Test]
    public void ProcessPage_DisplaysCurrentItem_WhenItemExists()
    {
        // Arrange
        var inboxItem = CreateInboxItem(
            id: 1,
            title: "Buy groceries",
            description: "Get milk and bread",
            type: "Thought"
        );

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(1);

        // Act
        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("Buy groceries"));

        // Assert - Item should be displayed
        cut.Markup.Should().Contain("Buy groceries");
        cut.Markup.Should().Contain("Get milk and bread");
        cut.Markup.Should().Contain("Thought");
    }

    [Test]
    public void ProcessPage_ShowsProgressBar_WhenProcessing()
    {
        // Arrange
        var inboxItem = CreateInboxItem(id: 1, title: "Test item");

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(5);

        // Act
        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("Test item"));

        // Assert - Progress should be visible
        cut.Markup.Should().Contain("1 / 5");
    }

    [Test]
    public void ProcessPage_ShowsAllDestinationButtons()
    {
        // Arrange
        var inboxItem = CreateInboxItem(id: 1, title: "Test item");

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(1);

        // Act
        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("Test item"));

        // Assert - All destination buttons should be visible
        cut.Markup.Should().Contain("Action");
        cut.Markup.Should().Contain("Project");
        cut.Markup.Should().Contain("Delegate");
        cut.Markup.Should().Contain("Reference");
        cut.Markup.Should().Contain("Someday");
        cut.Markup.Should().Contain("Trash");
    }

    [Test]
    public async Task ProcessPage_SelectingAction_ShowsActionDetailsSection()
    {
        // Arrange
        var inboxItem = CreateInboxItem(id: 1, title: "Test item");

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(1);

        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("Test item"));

        // Act - Click on Action destination
        var actionButton = cut.Find("button.ir-process-dest:has(.ir-process-dest-label:contains('Action'))");
        await actionButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert - Action details section should appear
        cut.Markup.Should().Contain("ACTION DETAILS");
        cut.Markup.Should().Contain("Context");
        cut.Markup.Should().Contain("Project");
        cut.Markup.Should().Contain("Time");
        cut.Markup.Should().Contain("Energy");
        cut.Markup.Should().Contain("Priority");
        cut.Markup.Should().Contain("Due Date");
    }

    [Test]
    public async Task ProcessPage_SelectingProject_ShowsProjectDetailsSection()
    {
        // Arrange
        var inboxItem = CreateInboxItem(id: 1, title: "Test item");

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(1);

        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("Test item"));

        // Act - Click on Project destination
        var projectButton = cut.Find("button.ir-process-dest:has(.ir-process-dest-label:contains('Project'))");
        await projectButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert - Project details section should appear
        cut.Markup.Should().Contain("PROJECT DETAILS");
        cut.Markup.Should().Contain("Desired Outcome");
    }

    [Test]
    public void ProcessPage_ShowsConfirmButton()
    {
        // Arrange
        var inboxItem = CreateInboxItem(id: 1, title: "Test item");

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(1);

        // Act
        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("Test item"));

        // Assert - Confirm button should be visible
        cut.Markup.Should().Contain("Confirm");
    }

    [Test]
    public void ProcessPage_ConfirmIsDisabled_WhenNoDestinationSelected()
    {
        // Arrange
        var inboxItem = CreateInboxItem(id: 1, title: "Test item");
        inboxItem.SuggestedDestination = null; // No suggestion

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(1);

        // Act
        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("Test item"));

        // Assert - Confirm button should be disabled (has disabled attribute)
        var confirmButton = cut.Find("button:contains('Confirm')");
        confirmButton.GetAttribute("disabled").Should().NotBeNull();
    }

    [Test]
    public void ProcessPage_ShowsHelpButton()
    {
        // Arrange
        var inboxItem = CreateInboxItem(id: 1, title: "Test item");

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(1);

        // Act
        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("Test item"));

        // Assert - Help button should be visible
        cut.Markup.Should().Contain("Help");
    }

    [Test]
    public void ProcessPage_ShowsExitButton()
    {
        // Arrange
        var inboxItem = CreateInboxItem(id: 1, title: "Test item");

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(1);

        // Act
        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("Test item"));

        // Assert - Exit button should be visible
        cut.Markup.Should().Contain("Exit");
    }

    [Test]
    public void ProcessPage_AppliesSuggestedDestination_WhenPresent()
    {
        // Arrange - Item with suggested destination
        var inboxItem = CreateInboxItem(id: 1, title: "Test item");
        inboxItem.SuggestedDestination = ProcessingDestination.Action;

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(1);

        // Act
        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("ACTION DETAILS"));

        // Assert - Action destination should be pre-selected (has "selected" class)
        var actionButton = cut.Find("button.ir-process-dest.selected");
        actionButton.TextContent.Should().Contain("Action");

        // And ACTION DETAILS section should be visible
        cut.Markup.Should().Contain("ACTION DETAILS");
    }

    [Test]
    public void ProcessPage_SingleItemMode_LoadsSpecificItem()
    {
        // Arrange - Specific item via route parameter
        var inboxItem = CreateInboxItem(id: 42, title: "Specific item");

        MockInboxService
            .Setup(x => x.GetByIdAsync(42))
            .ReturnsAsync(inboxItem);

        // Act - Render with ItemId parameter
        var cut = Render<ProcessPage>(p => p.Add(x => x.ItemId, 42));
        cut.WaitForState(() => cut.Markup.Contains("Specific item"));

        // Assert - Should show the specific item
        cut.Markup.Should().Contain("Specific item");

        // Verify the correct service method was called
        MockInboxService.Verify(x => x.GetByIdAsync(42), Times.Once);
    }

    // === Processing Confirmation Tests ===

    [Test]
    public async Task ProcessPage_ConfirmAsAction_CallsConvertToActionAsync()
    {
        // Arrange
        var inboxItem = CreateInboxItem(id: 1, title: "Test item");
        inboxItem.SuggestedDestination = ProcessingDestination.Action;

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(1);

        MockProcessingService
            .Setup(x => x.ConvertToActionAsync(It.IsAny<ConvertToActionDto>()))
            .ReturnsAsync(new ProcessingResultDto
            {
                Success = true,
                Outcome = ProcessingOutcome.ConvertedToAction,
                ResultingEntityId = 100
            });

        // After processing, return null (no more items)
        MockInboxService
            .SetupSequence(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem)
            .ReturnsAsync((InboxItemDto?)null);

        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("ACTION DETAILS"));

        // Act - Click confirm button
        var confirmButton = cut.Find("button:contains('Confirm')");
        await confirmButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert
        MockProcessingService.Verify(x => x.ConvertToActionAsync(It.Is<ConvertToActionDto>(
            dto => dto.InboxItemId == 1 && dto.Title == "Test item")), Times.Once);
    }

    [Test]
    public async Task ProcessPage_ConfirmAsProject_CallsConvertToProjectAsync()
    {
        // Arrange
        var inboxItem = CreateInboxItem(id: 1, title: "New project idea");

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(1);

        MockProcessingService
            .Setup(x => x.ConvertToProjectAsync(It.IsAny<ConvertToProjectDto>()))
            .ReturnsAsync(new ProcessingResultDto
            {
                Success = true,
                Outcome = ProcessingOutcome.ConvertedToProject,
                ResultingEntityId = 50
            });

        MockInboxService
            .SetupSequence(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem)
            .ReturnsAsync((InboxItemDto?)null);

        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("New project idea"));

        // Select Project destination
        var projectButton = cut.Find("button.ir-process-dest:has(.ir-process-dest-label:contains('Project'))");
        await projectButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        cut.WaitForState(() => cut.Markup.Contains("PROJECT DETAILS"));

        // Act - Click confirm
        var confirmButton = cut.Find("button:contains('Confirm')");
        await confirmButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert
        MockProcessingService.Verify(x => x.ConvertToProjectAsync(It.Is<ConvertToProjectDto>(
            dto => dto.InboxItemId == 1 && dto.ProjectTitle == "New project idea")), Times.Once);
    }

    [Test]
    public async Task ProcessPage_ConfirmAsReference_CallsConvertToReferenceAsync()
    {
        // Arrange
        var inboxItem = CreateInboxItem(id: 1, title: "Reference document");

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(1);

        MockProcessingService
            .Setup(x => x.ConvertToReferenceAsync(It.IsAny<ConvertToReferenceDto>()))
            .ReturnsAsync(new ProcessingResultDto
            {
                Success = true,
                Outcome = ProcessingOutcome.Reference,
                ResultingEntityId = 75
            });

        MockInboxService
            .SetupSequence(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem)
            .ReturnsAsync((InboxItemDto?)null);

        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("Reference document"));

        // Select Reference destination
        var refButton = cut.Find("button.ir-process-dest:has(.ir-process-dest-label:contains('Reference'))");
        await refButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Act - Click confirm
        var confirmButton = cut.Find("button:contains('Confirm')");
        await confirmButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert
        MockProcessingService.Verify(x => x.ConvertToReferenceAsync(It.Is<ConvertToReferenceDto>(
            dto => dto.InboxItemId == 1 && dto.Title == "Reference document")), Times.Once);
    }

    [Test]
    public async Task ProcessPage_ConfirmAsSomeday_CallsConvertToSomedayMaybeAsync()
    {
        // Arrange
        var inboxItem = CreateInboxItem(id: 1, title: "Maybe later");

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(1);

        MockProcessingService
            .Setup(x => x.ConvertToSomedayMaybeAsync(It.IsAny<ConvertToSomedayMaybeDto>()))
            .ReturnsAsync(new ProcessingResultDto
            {
                Success = true,
                Outcome = ProcessingOutcome.SomedayMaybe,
                ResultingEntityId = 25
            });

        MockInboxService
            .SetupSequence(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem)
            .ReturnsAsync((InboxItemDto?)null);

        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("Maybe later"));

        // Select Someday destination
        var somedayButton = cut.Find("button.ir-process-dest:has(.ir-process-dest-label:contains('Someday'))");
        await somedayButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Act - Click confirm
        var confirmButton = cut.Find("button:contains('Confirm')");
        await confirmButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert
        MockProcessingService.Verify(x => x.ConvertToSomedayMaybeAsync(It.Is<ConvertToSomedayMaybeDto>(
            dto => dto.InboxItemId == 1 && dto.Title == "Maybe later")), Times.Once);
    }

    [Test]
    public async Task ProcessPage_ConfirmAsTrash_CallsDeleteInboxItemAsync()
    {
        // Arrange
        var inboxItem = CreateInboxItem(id: 1, title: "Delete me");

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(1);

        MockProcessingService
            .Setup(x => x.DeleteInboxItemAsync(1))
            .ReturnsAsync(new ProcessingResultDto
            {
                Success = true,
                Outcome = ProcessingOutcome.Deleted
            });

        MockInboxService
            .SetupSequence(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem)
            .ReturnsAsync((InboxItemDto?)null);

        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("Delete me"));

        // Select Trash destination
        var trashButton = cut.Find("button.ir-process-dest:has(.ir-process-dest-label:contains('Trash'))");
        await trashButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Act - Click confirm
        var confirmButton = cut.Find("button:contains('Confirm')");
        await confirmButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert
        MockProcessingService.Verify(x => x.DeleteInboxItemAsync(1), Times.Once);
    }

    [Test]
    public async Task ProcessPage_ConfirmAsDelegate_AddsPrefix()
    {
        // Arrange
        var inboxItem = CreateInboxItem(id: 1, title: "Delegate this");
        inboxItem.Description = "Original description";

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(1);

        MockProcessingService
            .Setup(x => x.ConvertToActionAsync(It.IsAny<ConvertToActionDto>()))
            .ReturnsAsync(new ProcessingResultDto
            {
                Success = true,
                Outcome = ProcessingOutcome.ConvertedToAction,
                ResultingEntityId = 100
            });

        MockInboxService
            .SetupSequence(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem)
            .ReturnsAsync((InboxItemDto?)null);

        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("Delegate this"));

        // Select Delegate destination
        var delegateButton = cut.Find("button.ir-process-dest:has(.ir-process-dest-label:contains('Delegate'))");
        await delegateButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Act - Click confirm
        var confirmButton = cut.Find("button:contains('Confirm')");
        await confirmButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert - Description should have [DELEGATED] prefix
        MockProcessingService.Verify(x => x.ConvertToActionAsync(It.Is<ConvertToActionDto>(
            dto => dto.Description != null && dto.Description.StartsWith("[DELEGATED]"))), Times.Once);
    }

    [Test]
    public async Task ProcessPage_ValidationErrors_DisplaysInlineErrors()
    {
        // Arrange
        var inboxItem = CreateInboxItem(id: 1, title: "");
        inboxItem.SuggestedDestination = ProcessingDestination.Action;

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(1);

        MockProcessingService
            .Setup(x => x.ConvertToActionAsync(It.IsAny<ConvertToActionDto>()))
            .ReturnsAsync(new ProcessingResultDto
            {
                Success = false,
                ValidationErrors = new Dictionary<string, List<string>>
                {
                    { "Title", new List<string> { "Title is required" } }
                }
            });

        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("ACTION DETAILS"));

        // Act - Click confirm
        var confirmButton = cut.Find("button:contains('Confirm')");
        await confirmButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Wait for error to appear
        cut.WaitForState(() => cut.Markup.Contains("Title is required"));

        // Assert
        cut.Markup.Should().Contain("Title is required");
    }

    [Test]
    public async Task ProcessPage_ShowsUndoToast_AfterSuccessfulProcessing()
    {
        // Arrange
        var inboxItem = CreateInboxItem(id: 1, title: "Processed item");
        inboxItem.SuggestedDestination = ProcessingDestination.Trash;

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(1);

        MockProcessingService
            .Setup(x => x.DeleteInboxItemAsync(1))
            .ReturnsAsync(new ProcessingResultDto
            {
                Success = true,
                Outcome = ProcessingOutcome.Deleted
            });

        MockInboxService
            .SetupSequence(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem)
            .ReturnsAsync((InboxItemDto?)null);

        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("Processed item"));

        // Select Trash
        var trashButton = cut.Find("button.ir-process-dest:has(.ir-process-dest-label:contains('Trash'))");
        await trashButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Act - Click confirm
        var confirmButton = cut.Find("button:contains('Confirm')");
        await confirmButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Wait for toast
        cut.WaitForState(() => cut.Markup.Contains("Processed: Processed item"));

        // Assert - Undo toast should appear
        cut.Markup.Should().Contain("Processed: Processed item");
        cut.Markup.Should().Contain("Undo");
    }

    [Test]
    public void ProcessPage_ShowsSourcePath_WhenPresent()
    {
        // Arrange
        var inboxItem = CreateInboxItem(id: 1, title: "From file", sourcePath: "inbox/email.txt");

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(1);

        // Act
        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("From file"));

        // Assert - Source path should be displayed
        cut.Markup.Should().Contain("via");
        cut.Markup.Should().Contain("inbox/email.txt");
    }

    [Test]
    public void ProcessPage_ShowsItemDescription_WhenPresent()
    {
        // Arrange
        var inboxItem = CreateInboxItem(id: 1, title: "Has description", description: "Detailed notes here");

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(1);

        // Act
        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("Has description"));

        // Assert
        cut.Markup.Should().Contain("Detailed notes here");
    }

    [Test]
    public void ProcessPage_ShowsNextActionCheckbox_WhenActionSelected()
    {
        // Arrange
        var inboxItem = CreateInboxItem(id: 1, title: "Test");
        inboxItem.SuggestedDestination = ProcessingDestination.Action;

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync(inboxItem);

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(1);

        // Act
        var cut = Render<ProcessPage>();
        cut.WaitForState(() => cut.Markup.Contains("ACTION DETAILS"));

        // Assert - Next Action checkbox should be visible
        cut.Markup.Should().Contain("Next Action");
        cut.Find("input[type='checkbox']").Should().NotBeNull();
    }
}