using Bunit;
using FluentAssertions;
using GTDApp.Features.Inbox;
using GTDApp.Features.Processing;
using GTDApp.Features.Processing.UI;

namespace GTDApp.Tests.Components;

[Property("Category", "Slow")]
public class ProcessPageTests : GTDApp.Tests.Components.ComponentTestBase, System.IDisposable, System.IAsyncDisposable{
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
}