using Bunit;
using GTDApp.Features.Contexts;
using GTDApp.Features.Inbox;
using GTDApp.Features.Inbox.UI;
using GTDApp.Features.Projects;
using Microsoft.Extensions.DependencyInjection;

namespace GTDApp.Tests.Components;

public class InboxPageTests : ComponentTestBase
{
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

    // === Quick Capture Tests ===

    [Test]
    public async Task InboxPage_QuickCapture_CallsCreateAsync()
    {
        // Arrange
        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(new List<InboxItemDto>());

        MockInboxService
            .Setup(x => x.CreateAsync(It.IsAny<string>()))
            .ReturnsAsync(CreateInboxItem(id: 1, title: "New item"));

        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("Inbox Zero"));

        // Enter text in the capture input (uses oninput event) - find the one inside the autocomplete wrapper
        var input = cut.Find(".ir-autocomplete-wrapper input[type='text']");
        await input.InputAsync(new ChangeEventArgs { Value = "New task to capture" });

        // Act - Click the Add button
        var addButton = cut.Find("button:contains('Add')");
        await addButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert - CreateAsync should have been called with the trimmed input
        MockInboxService.Verify(x => x.CreateAsync("New task to capture"), Times.Once);
    }

    [Test]
    public void InboxPage_ShowsPlaceholder_WithHints()
    {
        // Arrange
        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(new List<InboxItemDto>());

        // Act
        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("Inbox Zero"));

        // Assert - Placeholder should contain syntax hints
        cut.Markup.Should().Contain("Quick capture");
        cut.Markup.Should().Contain("@context");
        cut.Markup.Should().Contain("+project");
    }

    [Test]
    public void InboxPage_ShowsInboxHeader()
    {
        // Arrange
        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(new List<InboxItemDto>());

        // Act
        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("Inbox Zero"));

        // Assert - Page header should show "Inbox"
        cut.Find(".ir-page-title").TextContent.Should().Contain("Inbox");
    }

    // === Date Formatting Tests ===

    [Test]
    public void InboxPage_FormatDate_ShowsTimeForToday()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var items = new List<InboxItemDto>
        {
            CreateInboxItem(id: 1, title: "Today item", capturedAt: now)
        };

        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(items);

        // Act
        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("Today item"));

        // Assert - Should show time format (contains AM or PM)
        var markup = cut.Markup;
        (markup.Contains("AM") || markup.Contains("PM")).Should().BeTrue();
    }

    [Test]
    public void InboxPage_FormatDate_ShowsYesterdayLabel()
    {
        // Arrange
        var yesterday = DateTime.UtcNow.AddDays(-1);
        var items = new List<InboxItemDto>
        {
            CreateInboxItem(id: 1, title: "Yesterday item", capturedAt: yesterday)
        };

        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(items);

        // Act
        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("Yesterday item"));

        // Assert
        cut.Markup.Should().Contain("Yesterday");
    }

    [Test]
    public void InboxPage_FormatDate_ShowsDayOfWeekForRecentDates()
    {
        // Arrange - Use a date 3 days ago
        var threeDaysAgo = DateTime.UtcNow.AddDays(-3);
        var items = new List<InboxItemDto>
        {
            CreateInboxItem(id: 1, title: "Recent item", capturedAt: threeDaysAgo)
        };

        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(items);

        // Act
        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("Recent item"));

        // Assert - Should show abbreviated day of week (Mon, Tue, Wed, etc.)
        var dayAbbreviations = new[] { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
        dayAbbreviations.Any(d => cut.Markup.Contains(d)).Should().BeTrue();
    }

    [Test]
    public void InboxPage_FormatDate_ShowsMonthDayForOlderDates()
    {
        // Arrange - Use a date 2 weeks ago
        var twoWeeksAgo = DateTime.UtcNow.AddDays(-14);
        var items = new List<InboxItemDto>
        {
            CreateInboxItem(id: 1, title: "Old item", capturedAt: twoWeeksAgo)
        };

        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(items);

        // Act
        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("Old item"));

        // Assert - Should show month and day (e.g., "Dec 18")
        var monthAbbreviations = new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
        monthAbbreviations.Any(m => cut.Markup.Contains(m)).Should().BeTrue();
    }

    // === Badge Variant Tests ===

    [Test]
    public void InboxPage_GetBadgeVariant_EmailIsInfo()
    {
        // Arrange
        var items = new List<InboxItemDto>
        {
            CreateInboxItem(id: 1, title: "Email test", type: "Email")
        };

        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(items);

        // Act
        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("Email test"));

        // Assert - Email should have info badge
        cut.Find(".ir-badge-info").Should().NotBeNull();
    }

    [Test]
    public void InboxPage_GetBadgeVariant_UrlIsSuccess()
    {
        // Arrange
        var items = new List<InboxItemDto>
        {
            CreateInboxItem(id: 1, title: "URL test", type: "Url")
        };

        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(items);

        // Act
        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("URL test"));

        // Assert - URL should have success badge with Link label
        cut.Find(".ir-badge-success").TextContent.Should().Be("Link");
    }

    [Test]
    public void InboxPage_GetBadgeVariant_FileReferenceIsNeutral()
    {
        // Arrange
        var items = new List<InboxItemDto>
        {
            CreateInboxItem(id: 1, title: "File test", type: "FileReference")
        };

        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(items);

        // Act
        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("File test"));

        // Assert - FileReference should have neutral badge with File label
        cut.Find(".ir-badge-neutral").TextContent.Should().Be("File");
    }

    [Test]
    public void InboxPage_GetTypeLabel_ThoughtIsThought()
    {
        // Arrange
        var items = new List<InboxItemDto>
        {
            CreateInboxItem(id: 1, title: "Thought test", type: "Thought")
        };

        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(items);

        // Act
        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("Thought test"));

        // Assert - Thought should show as "Thought"
        cut.Find(".ir-badge").TextContent.Should().Be("Thought");
    }

    // === OnChange Event Tests ===

    [Test]
    public async Task InboxPage_OnChange_ReloadsItems()
    {
        // Arrange
        CaptureInboxOnChange();

        var initialItems = new List<InboxItemDto>
        {
            CreateInboxItem(id: 1, title: "Initial item")
        };

        var updatedItems = new List<InboxItemDto>
        {
            CreateInboxItem(id: 1, title: "Initial item"),
            CreateInboxItem(id: 2, title: "New item after change")
        };

        MockInboxService
            .SetupSequence(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(initialItems)
            .ReturnsAsync(updatedItems);

        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("Initial item"));

        // Act - Trigger OnChange
        await InvokeInboxServiceOnChangeAsync();

        // Wait for new item
        cut.WaitForState(() => cut.Markup.Contains("New item after change"));

        // Assert
        cut.Markup.Should().Contain("New item after change");
        cut.Markup.Should().Contain("2 items");
    }

    [Test]
    public void InboxPage_ItemsOrderedByNewest()
    {
        // Arrange
        var oldItem = CreateInboxItem(id: 1, title: "Old item", capturedAt: DateTime.UtcNow.AddHours(-2));
        var newItem = CreateInboxItem(id: 2, title: "New item", capturedAt: DateTime.UtcNow);
        var items = new List<InboxItemDto> { oldItem, newItem };

        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(items);

        // Act
        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("New item"));

        // Assert - New item should appear before old item in the markup
        var newIndex = cut.Markup.IndexOf("New item");
        var oldIndex = cut.Markup.IndexOf("Old item");
        newIndex.Should().BeLessThan(oldIndex);
    }

    [Test]
    public async Task InboxPage_ProcessAllButton_NavigatesToProcessPage()
    {
        // Arrange
        var items = new List<InboxItemDto>
        {
            CreateInboxItem(id: 1, title: "Item 1"),
            CreateInboxItem(id: 2, title: "Item 2")
        };

        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(items);

        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("Process All"));

        // Act - Click Process All button
        var processAllButton = cut.Find("button:contains('Process All')");
        await processAllButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert - Should navigate to /process (without specific item ID)
        var navManager = Services.GetRequiredService<Bunit.TestDoubles.BunitNavigationManager>();
        navManager.Uri.Should().EndWith("/process");
    }

    [Test]
    public void InboxPage_LoadsContextsAndProjects()
    {
        // Arrange
        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(new List<InboxItemDto>());

        MockContextService
            .Setup(x => x.GetActiveContextsAsync())
            .ReturnsAsync(new List<ContextDto> { CreateContext(id: 1, name: "Home") });

        MockProjectService
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<ProjectDto> { CreateProject(id: 1, title: "Project 1") });

        // Act
        var cut = Render<InboxPage>();
        cut.WaitForState(() => cut.Markup.Contains("Inbox Zero"));

        // Assert - Services should have been called to load contexts and projects
        MockContextService.Verify(x => x.GetActiveContextsAsync(), Times.AtLeastOnce);
        MockProjectService.Verify(x => x.GetActiveProjectsAsync(), Times.AtLeastOnce);
    }
}