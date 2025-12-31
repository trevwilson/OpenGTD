using Bunit;
using FluentAssertions;
using GTDApp.Features.Inbox;
using GTDApp.Features.Inbox.UI;
using Microsoft.Extensions.DependencyInjection;

namespace GTDApp.Tests.Components;

public class InboxPageTests : GTDApp.Tests.Components.ComponentTestBase, System.IDisposable, System.IAsyncDisposable{
    [Test]
    public void InboxPage_ShowsLoadingIndicator_WhenInitiallyLoading()
    {
        // Arrange - Create a task completion source to control async loading
        var loadingTcs = new TaskCompletionSource<List<InboxItemDto>>();
        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .Returns(loadingTcs.Task);

        // Act - Render without completing the load
        var cut = Render<InboxPage>();

        // Assert - Should show loading state
        cut.Markup.Should().Contain("Loading...");
        cut.Markup.Should().Contain("Fetching inbox items...");
    }

    [Test]
    public void InboxPage_ShowsEmptyState_WhenNoItems()
    {
        // Arrange - Setup service to return empty list
        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(new List<InboxItemDto>());

        // Act
        var cut = Render<InboxPage>();

        // Wait for async load to complete (polls quickly, no fixed delay)
        cut.WaitForState(() => cut.Markup.Contains("Inbox Zero"));

        // Assert - Should show empty state
        cut.Markup.Should().Contain("Inbox Zero");
        cut.Markup.Should().Contain("Nothing to process");
    }

    [Test]
    public void InboxPage_DisplaysItems_WhenItemsExist()
    {
        // Arrange
        var items = new List<InboxItemDto>
        {
            CreateInboxItem(id: 1, title: "Buy groceries", type: "Thought"),
            CreateInboxItem(id: 2, title: "Call plumber", type: "Email")
        };

        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(items);

        // Act
        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("Buy groceries"));

        // Assert - Both items should be displayed
        cut.Markup.Should().Contain("Buy groceries");
        cut.Markup.Should().Contain("Call plumber");
        cut.Markup.Should().Contain("2 items");
    }

    [Test]
    public void InboxPage_ShowsProcessAllButton_WhenItemsExist()
    {
        // Arrange
        var items = new List<InboxItemDto>
        {
            CreateInboxItem(id: 1, title: "Test item")
        };

        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(items);

        // Act
        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("Test item"));

        // Assert - Process All button should be visible
        cut.Markup.Should().Contain("Process All");
    }

    [Test]
    public void InboxPage_HidesProcessAllButton_WhenNoItems()
    {
        // Arrange
        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(new List<InboxItemDto>());

        // Act
        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("Inbox Zero"));

        // Assert - Process All button should not be visible
        cut.Markup.Should().NotContain("Process All");
    }

    [Test]
    public void InboxPage_DisplaysItemType_WithBadge()
    {
        // Arrange
        var items = new List<InboxItemDto>
        {
            CreateInboxItem(id: 1, title: "Email item", type: "Email"),
            CreateInboxItem(id: 2, title: "URL item", type: "Url")
        };

        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(items);

        // Act
        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("Email item"));

        // Assert - Type badges should show friendly labels
        cut.Markup.Should().Contain("Email");
        cut.Markup.Should().Contain("Link"); // "Url" maps to "Link"
    }

    [Test]
    public void InboxPage_DisplaysSourcePath_WhenPresent()
    {
        // Arrange
        var items = new List<InboxItemDto>
        {
            CreateInboxItem(id: 1, title: "File item", sourcePath: "/path/to/file.txt")
        };

        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(items);

        // Act
        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("File item"));

        // Assert - Source path should be displayed
        cut.Markup.Should().Contain("/path/to/file.txt");
    }

    [Test]
    public async Task InboxPage_DeleteButton_CallsDeleteAsync()
    {
        // Arrange
        var items = new List<InboxItemDto>
        {
            CreateInboxItem(id: 42, title: "Delete me")
        };

        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(items);

        MockInboxService
            .Setup(x => x.DeleteAsync(42))
            .Returns(Task.CompletedTask);

        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("Delete me"));

        // Act - Find and click the delete button (the trash icon button)
        var deleteButton = cut.Find("button[title='Delete']");
        await deleteButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert - DeleteAsync should have been called with the item ID
        MockInboxService.Verify(x => x.DeleteAsync(42), Times.Once);
    }

    [Test]
    public async Task InboxPage_ProcessButton_NavigatesToProcessPage()
    {
        // Arrange
        var items = new List<InboxItemDto>
        {
            CreateInboxItem(id: 123, title: "Process me")
        };

        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(items);

        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("Process me"));

        // Act - Find and click the process button (the arrow icon)
        var processButton = cut.Find("button[title='Process']");
        await processButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert - Should have navigated to process page
        var navManager = Services.GetRequiredService<Bunit.TestDoubles.BunitNavigationManager>();
        navManager.Uri.Should().EndWith("/process/123");
    }

    [Test]
    public async Task InboxPage_CardClick_NavigatesToProcessPage()
    {
        // Arrange
        var items = new List<InboxItemDto>
        {
            CreateInboxItem(id: 456, title: "Click me")
        };

        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(items);

        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("Click me"));

        // Act - Click the card itself
        var card = cut.Find(".ir-inbox-card");
        await card.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert - Should have navigated to process page
        var navManager = Services.GetRequiredService<Bunit.TestDoubles.BunitNavigationManager>();
        navManager.Uri.Should().EndWith("/process/456");
    }

    [Test]
    public void InboxPage_QuickCapture_DisabledWhenEmpty()
    {
        // Arrange
        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(new List<InboxItemDto>());

        // Act
        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("Inbox Zero"));

        // Assert - Add button should be disabled when input is empty
        var addButton = cut.Find("button:contains('Add')");
        addButton.GetAttribute("disabled").Should().NotBeNull();
    }
}