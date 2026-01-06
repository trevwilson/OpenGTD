using Bunit;
using GTDApp.Features.Contexts;
using GTDApp.Features.Inbox;
using GTDApp.Features.Projects;
using GTDApp.Shared.Persistence;
using GTDApp.Tests.Helpers;
using GTDApp.Web.Components.Pages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GTDApp.Tests.Components;

public class HomePageTests : ComponentTestBase, IDisposable
{
    private readonly string _dbName;
    private readonly GTDDbContext _dbContext;
    private readonly IDbContextFactory<GTDDbContext> _dbContextFactory;
    private readonly Mock<ILogger<Home>> _mockLogger;

    public HomePageTests()
    {
        _dbName = Guid.NewGuid().ToString();
        _dbContext = TestDbContextFactory.CreateInMemoryContext(_dbName);
        _dbContextFactory = TestDbContextFactory.CreateFactory(_dbContext, _dbName);
        _mockLogger = new Mock<ILogger<Home>>();

        Services.AddSingleton(_dbContextFactory);
        Services.AddSingleton(_mockLogger.Object);
    }

    public new void Dispose()
    {
        _dbContext.Dispose();
        TestDbContextFactory.CleanupDatabase(_dbName);
        base.Dispose();
    }

    [Test]
    public void HomePage_ShowsQuickCapture_WithPlaceholder()
    {
        // Arrange & Act
        var cut = Render<Home>();

        // Assert - Quick capture section should be visible with placeholder text
        cut.Markup.Should().Contain("Quick Capture");
        cut.Markup.Should().Contain("Quick capture...");
        cut.Markup.Should().Contain("@context");
        cut.Markup.Should().Contain("+project");
    }

    [Test]
    public void HomePage_AddButton_DisabledWhenEmpty()
    {
        // Arrange & Act
        var cut = Render<Home>();

        // Assert - Add button should be disabled when input is empty
        var addButton = cut.Find("button:contains('Add')");
        addButton.GetAttribute("disabled").Should().NotBeNull();
    }

    [Test]
    public async Task HomePage_QuickCapture_CallsCreateAsync()
    {
        // Arrange
        MockInboxService
            .Setup(x => x.CreateAsync(It.IsAny<string>()))
            .ReturnsAsync(CreateInboxItem(id: 1, title: "New task"));

        var cut = Render<Home>();

        // Enter text in the capture input
        var input = cut.Find(".ir-autocomplete-wrapper input[type='text']");
        await input.InputAsync(new ChangeEventArgs { Value = "New task to capture" });

        // Act - Click the Add button
        var addButton = cut.Find("button:contains('Add')");
        await addButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert - CreateAsync should have been called with the trimmed input
        MockInboxService.Verify(x => x.CreateAsync("New task to capture"), Times.Once);
    }

    [Test]
    public async Task HomePage_QuickCapture_ClearsInputAfterSuccess()
    {
        // Arrange
        MockInboxService
            .Setup(x => x.CreateAsync(It.IsAny<string>()))
            .ReturnsAsync(CreateInboxItem(id: 1, title: "Task"));

        var cut = Render<Home>();

        var input = cut.Find(".ir-autocomplete-wrapper input[type='text']");
        await input.InputAsync(new ChangeEventArgs { Value = "Task to add" });

        // Act - Click the Add button
        var addButton = cut.Find("button:contains('Add')");
        await addButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Wait for state to update
        cut.WaitForState(() => cut.Find(".ir-autocomplete-wrapper input[type='text']").GetAttribute("value") == "");

        // Assert - Input should be cleared
        var inputAfter = cut.Find(".ir-autocomplete-wrapper input[type='text']");
        inputAfter.GetAttribute("value").Should().BeEmpty();
    }

    [Test]
    public async Task HomePage_QuickCapture_ShowsErrorOnFailure()
    {
        // Arrange - Setup service to throw
        MockInboxService
            .Setup(x => x.CreateAsync(It.IsAny<string>()))
            .ThrowsAsync(new Exception("Database error"));

        var cut = Render<Home>();

        var input = cut.Find(".ir-autocomplete-wrapper input[type='text']");
        await input.InputAsync(new ChangeEventArgs { Value = "Task to add" });

        // Act - Click the Add button
        var addButton = cut.Find("button:contains('Add')");
        await addButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Wait for error message
        cut.WaitForState(() => cut.Markup.Contains("Failed to capture"));

        // Assert - Error message should be displayed
        cut.Markup.Should().Contain("Failed to capture");
        cut.Markup.Should().Contain("ir-capture-error");
    }

    [Test]
    public async Task HomePage_QuickCapture_ErrorClearsOnInput()
    {
        // Arrange - Setup service to throw first, then succeed
        MockInboxService
            .SetupSequence(x => x.CreateAsync(It.IsAny<string>()))
            .ThrowsAsync(new Exception("Database error"))
            .ReturnsAsync(CreateInboxItem(id: 1, title: "Task"));

        var cut = Render<Home>();

        var input = cut.Find(".ir-autocomplete-wrapper input[type='text']");
        await input.InputAsync(new ChangeEventArgs { Value = "Task" });

        // First click - should fail
        var addButton = cut.Find("button:contains('Add')");
        await addButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        cut.WaitForState(() => cut.Markup.Contains("Failed to capture"));
        cut.Markup.Should().Contain("ir-capture-error");

        // Act - Type again (should clear error)
        await input.InputAsync(new ChangeEventArgs { Value = "New task" });

        // Assert - Error should be cleared
        cut.Markup.Should().NotContain("ir-capture-error");
    }

    [Test]
    public void HomePage_ShowsGoToInboxButton()
    {
        // Arrange & Act
        var cut = Render<Home>();

        // Assert - Go to Inbox button should be visible in the capture section
        cut.FindAll("button:contains('Go to Inbox')").Should().NotBeEmpty();
    }

    [Test]
    public async Task HomePage_GoToInboxButton_NavigatesToInbox()
    {
        // Arrange
        var cut = Render<Home>();

        // Find the Go to Inbox button in the capture section (there are multiple, get the ghost variant one)
        var inboxButtons = cut.FindAll("button:contains('Go to Inbox')");
        var captureInboxButton = inboxButtons[inboxButtons.Count - 1]; // The one in the capture card

        // Act - Click the button
        await captureInboxButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert - Should have navigated to inbox
        var navManager = Services.GetRequiredService<Bunit.TestDoubles.BunitNavigationManager>();
        navManager.Uri.Should().EndWith("/inbox");
    }

    [Test]
    public void HomePage_LoadsContextsAndProjects()
    {
        // Arrange
        MockContextService
            .Setup(x => x.GetActiveContextsAsync())
            .ReturnsAsync(new List<ContextDto> { CreateContext(id: 1, name: "Home") });

        MockProjectService
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<ProjectDto> { CreateProject(id: 1, title: "Project 1") });

        // Act
        var cut = Render<Home>();

        // Assert - Services should have been called to load contexts and projects
        MockContextService.Verify(x => x.GetActiveContextsAsync(), Times.AtLeastOnce);
        MockProjectService.Verify(x => x.GetActiveProjectsAsync(), Times.AtLeastOnce);
    }

    [Test]
    public void HomePage_ShowsDashboardMetrics()
    {
        // Arrange & Act
        var cut = Render<Home>();

        // Assert - Dashboard cards should be visible
        cut.Markup.Should().Contain("Inbox");
        cut.Markup.Should().Contain("Next Actions");
        cut.Markup.Should().Contain("Active Projects");
    }

    [Test]
    public async Task HomePage_OnInboxChange_UpdatesCount()
    {
        // Arrange
        CaptureInboxOnChange();

        MockInboxService
            .SetupSequence(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(0)
            .ReturnsAsync(5);

        var cut = Render<Home>();

        // Initial count should be 0
        cut.Markup.Should().Contain(">0</div>");

        // Act - Trigger OnChange
        await InvokeInboxServiceOnChangeAsync();

        // Wait for update
        cut.WaitForState(() => cut.Markup.Contains(">5</div>"));

        // Assert - Count should be updated
        cut.Markup.Should().Contain(">5</div>");
    }
}
