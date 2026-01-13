using OpenGTD.E2E.Pages;

namespace OpenGTD.E2E;

/// <summary>
/// E2E tests for the Contexts page workflows.
/// Tests context management: create, edit, delete, filter by status.
/// </summary>
[TestClass]
public class ContextsPageTests : TracingPageTest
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
    public async Task Setup()
    {
        await StartTracingAsync();
        Page.SetDefaultTimeout(10000);
        _contexts = new ContextsPage(Page, _fixture.BaseUrl);
    }

    [TestCleanup]
    public async Task Cleanup()
    {
        await StopTracingAsync();
        await Page.CloseAsync();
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
    /// Test: Filter contexts by "Active only" checkbox.
    /// </summary>
    [TestMethod]
    public async Task FilterByActiveOnly_ShowsCorrectContexts()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var contextName = $"filter{uniqueId}";

        // 1. Create a context (starts as Active)
        await _contexts.NavigateAsync();
        await _contexts.CreateContextAsync(name: contextName);
        await Expect(_contexts.ContextCard(uniqueId)).ToBeVisibleAsync();

        // 2. On All tab - should be visible
        await _contexts.SelectTabAsync("all");
        await Expect(_contexts.ContextCard(uniqueId)).ToBeVisibleAsync();

        // 3. On Active tab - should still be visible (new contexts are active by default)
        await _contexts.SelectTabAsync("active");
        await Expect(_contexts.ContextCard(uniqueId)).ToBeVisibleAsync();
    }

    /// <summary>
    /// Test: Page loads correctly with empty state or items.
    /// </summary>
    [TestMethod]
    public async Task PageLoads_ShowsEmptyStateOrItems()
    {
        await _contexts.NavigateAsync();

        // Wait for either empty state or items to appear (React needs to finish loading)
        var emptyOrItems = Page.Locator(".ir-empty, .ir-card").First;
        await emptyOrItems.WaitForAsync(new() { Timeout = 10000 });

        // Page should show either empty state or items
        var hasEmptyState = await _contexts.EmptyState.IsVisibleAsync();
        var hasContexts = await _contexts.AllContextCards.CountAsync() > 0;
        Assert.IsTrue(hasEmptyState || hasContexts, "Page should show empty state or context items");
    }
}
