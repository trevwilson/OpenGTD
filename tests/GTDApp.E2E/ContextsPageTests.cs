using GTDApp.E2E.Pages;
using Microsoft.Playwright.MSTest;

namespace GTDApp.E2E;

/// <summary>
/// E2E tests for the Contexts page workflows.
/// Tests context management: create, edit, delete, filter by status.
/// </summary>
[TestClass]
public class ContextsPageTests : PageTest
{
    private static GtdAppFixture _fixture = null!;
    private ContextsPage _contexts = null!;

    [ClassInitialize]
    public static async Task ClassSetup(TestContext _)
    {
        _fixture = new GtdAppFixture();
        await _fixture.StartAsync();
    }

    [ClassCleanup]
    public static async Task ClassCleanup()
    {
        await _fixture.DisposeAsync();
    }

    [TestInitialize]
    public void Setup()
    {
        Page.SetDefaultTimeout(10000);
        _contexts = new ContextsPage(Page, _fixture.BaseUrl);
    }

    [TestCleanup]
    public async Task Cleanup()
    {
        await Page.CloseAsync();  // Close browser page, dropping SignalR connection
    }

    /// <summary>
    /// Test: Contexts page navigates and loads successfully.
    /// </summary>
    [TestMethod]
    public async Task ContextsPage_NavigatesSuccessfully()
    {
        await _contexts.NavigateAsync();
        await Expect(_contexts.Header).ToBeVisibleAsync();
    }

    /// <summary>
    /// Test: Create a new context via the modal.
    /// </summary>
    [TestMethod]
    public async Task CreateContext_AppearsInList()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var contextName = $"gym{uniqueId}";

        // 1. Navigate to contexts page
        await _contexts.NavigateAsync();

        // 2. Create a new context
        await _contexts.CreateContextAsync(
            name: contextName,
            description: "At the gym with equipment access"
        );

        // 3. Verify the context appears in the list
        await Expect(_contexts.ContextCard(uniqueId)).ToBeVisibleAsync();
    }

    /// <summary>
    /// Test: Create context with icon.
    /// </summary>
    [TestMethod]
    public async Task CreateContextWithIcon_ShowsIconInList()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var contextName = $"office{uniqueId}";

        // 1. Navigate and create context with icon
        await _contexts.NavigateAsync();
        await _contexts.CreateContextAsync(
            name: contextName,
            icon: "🏢"
        );

        // 2. Verify the context appears
        await Expect(_contexts.ContextCard(uniqueId)).ToBeVisibleAsync();
    }

    /// <summary>
    /// Test: Click on context opens edit modal.
    /// </summary>
    [TestMethod]
    public async Task ClickContext_OpensEditModal()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var contextName = $"edit{uniqueId}";

        // 1. Create a context
        await _contexts.NavigateAsync();
        await _contexts.CreateContextAsync(name: contextName);
        await Expect(_contexts.ContextCard(uniqueId)).ToBeVisibleAsync();

        // 2. Click on the context
        await _contexts.ClickContextAsync(uniqueId);

        // 3. Edit modal should appear
        await Expect(_contexts.EditModal).ToBeVisibleAsync();
    }

    /// <summary>
    /// Test: Delete a context.
    /// </summary>
    [TestMethod]
    public async Task DeleteContext_RemovesFromList()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var contextName = $"delete{uniqueId}";

        // 1. Create a context
        await _contexts.NavigateAsync();
        await _contexts.CreateContextAsync(name: contextName);
        await Expect(_contexts.ContextCard(uniqueId)).ToBeVisibleAsync();

        // 2. Delete the context
        await _contexts.DeleteContextAsync(uniqueId);

        // 3. Verify context is gone
        await Expect(_contexts.ContextCard(uniqueId)).Not.ToBeVisibleAsync();
    }

    /// <summary>
    /// Test: Filter contexts by status tabs.
    /// </summary>
    [TestMethod]
    public async Task FilterByStatusTabs_ShowsCorrectContexts()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var contextName = $"filter{uniqueId}";

        // 1. Create a context (starts as Active)
        await _contexts.NavigateAsync();
        await _contexts.CreateContextAsync(name: contextName);
        await Expect(_contexts.ContextCard(uniqueId)).ToBeVisibleAsync();

        // 2. Switch to All tab - should be visible
        await _contexts.SelectTabAsync("all");
        await Expect(_contexts.ContextCard(uniqueId)).ToBeVisibleAsync();

        // 3. Switch to Active tab - should be visible (new contexts are active by default)
        await _contexts.SelectTabAsync("active");
        await Expect(_contexts.ContextCard(uniqueId)).ToBeVisibleAsync();

        // 4. Switch to Inactive tab - should NOT be visible
        await _contexts.SelectTabAsync("inactive");
        await Expect(_contexts.ContextCard(uniqueId)).Not.ToBeVisibleAsync();
    }

    /// <summary>
    /// Test: Seed data contexts are present.
    /// The app seeds common contexts like @phone, @computer, @errands.
    /// </summary>
    [TestMethod]
    public async Task SeedDataContexts_ArePresent()
    {
        await _contexts.NavigateAsync();

        // Switch to All tab to see all contexts
        await _contexts.SelectTabAsync("all");

        // Check for some common seed contexts (may vary based on seed data)
        var hasContexts = await _contexts.AllContextCards.CountAsync() > 0;
        Assert.IsTrue(hasContexts, "Expected seed data to create some contexts");
    }
}
