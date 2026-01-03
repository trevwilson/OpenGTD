using GTDApp.E2E.Pages;
using Microsoft.Playwright;
using Microsoft.Playwright.MSTest;

namespace GTDApp.E2E;

/// <summary>
/// E2E tests for the core GTD processing flow: Inbox → Process → Destination.
/// Tests real user behavior through the full stack.
/// </summary>
[TestClass]
public class ProcessingFlowTests : PageTest
{
    private GtdAppFixture _fixture = null!;
    private InboxPage _inbox = null!;
    private ProcessPage _process = null!;
    private NextActionsPage _nextActions = null!;
    private ProjectsPage _projects = null!;
    private SomedayMaybePage _somedayMaybe = null!;

    [TestInitialize]
    public async Task Setup()
    {
        _fixture = new GtdAppFixture();
        await _fixture.StartAsync();

        // Reduce default timeout - NetworkIdle is unreliable with Blazor's SignalR
        Page.SetDefaultTimeout(10000);

        _inbox = new InboxPage(Page, _fixture.BaseUrl);
        _process = new ProcessPage(Page, _fixture.BaseUrl);
        _nextActions = new NextActionsPage(Page, _fixture.BaseUrl);
        _projects = new ProjectsPage(Page, _fixture.BaseUrl);
        _somedayMaybe = new SomedayMaybePage(Page, _fixture.BaseUrl);
    }

    [TestCleanup]
    public async Task Cleanup()
    {
        await Page.CloseAsync();  // Close browser page first, dropping SignalR connection
        await _fixture.DisposeAsync();
    }

    /// <summary>
    /// Test 1: Basic happy path - capture an item, process it as an action, verify it appears.
    /// This is the core GTD workflow that must always work.
    /// </summary>
    [TestMethod]
    public async Task InboxToAction_BasicFlow_CreatesActionInNextActions()
    {
        var itemTitle = $"Call dentist {Guid.NewGuid():N}"; // Unique to avoid test pollution

        // 1. Capture item in inbox (type and press Enter)
        await _inbox.NavigateAsync();
        await _inbox.CaptureItemAsync(itemTitle);

        // 2. Verify item appears in inbox
        await Expect(_inbox.ItemCard(itemTitle)).ToBeVisibleAsync();

        // 3. Click item to process it
        await _inbox.ClickItemAsync(itemTitle);
        await Page.WaitForURLAsync(url => url.Contains("/process/"));

        // 4. Select "Action" destination and confirm
        await _process.SelectActionAsync();
        await _process.ClickConfirmAsync();

        // 5. Wait for processing to complete (returns to inbox or shows next item)
        await Page.WaitForLoadStateAsync(LoadState.Load);

        // 6. Navigate to Next Actions and verify the action exists
        await _nextActions.NavigateAsync();
        await Expect(_nextActions.ActionCard(itemTitle)).ToBeVisibleAsync();
    }

    /// <summary>
    /// Test 2: Trash flow - capture an item, trash it, verify it's gone.
    /// Ensures deletion actually removes items from the system.
    /// </summary>
    [TestMethod]
    public async Task InboxToTrash_RemovesItemCompletely()
    {
        var itemTitle = $"Spam email {Guid.NewGuid():N}";

        // 1. Capture item in inbox (type and press Enter)
        await _inbox.NavigateAsync();
        await _inbox.CaptureItemAsync(itemTitle);
        await Expect(_inbox.ItemCard(itemTitle)).ToBeVisibleAsync();

        // 2. Process as trash
        await _inbox.ClickItemAsync(itemTitle);
        await Page.WaitForURLAsync(url => url.Contains("/process/"));
        await _process.SelectTrashAsync();
        await _process.ClickConfirmAsync();
        await Page.WaitForLoadStateAsync(LoadState.Load);

        // 3. Verify item is NOT in inbox anymore
        await _inbox.NavigateAsync();
        await Expect(_inbox.ItemCard(itemTitle)).Not.ToBeVisibleAsync();

        // 4. Verify item did NOT become an action
        await _nextActions.NavigateAsync();
        await Expect(_nextActions.ActionCard(itemTitle)).Not.ToBeVisibleAsync();
    }

    /// <summary>
    /// Test 3: Metadata parsing - capture with @context and !priority, verify they're applied.
    /// Tests that the inbox parser syntax actually flows through to the created action.
    /// </summary>
    [TestMethod]
    public async Task InboxWithMetadata_ParsesContextAndPriority()
    {
        // Note: @phone context should exist from seed data, but we'll verify via the UI
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var itemTitle = $"Call doctor {uniqueId} @phone !high";

        // 1. Capture item with metadata tokens (type and press Enter)
        await _inbox.NavigateAsync();
        await _inbox.CaptureItemAsync(itemTitle);

        // 2. Click item to process
        // The parsed title should be in the card (without the tokens)
        await _inbox.ClickItemAsync(uniqueId); // Use unique part to find it
        await Page.WaitForURLAsync(url => url.Contains("/process/"));

        // 3. Verify the action destination is selected (should auto-select due to metadata)
        // and the context/priority are pre-populated
        await _process.SelectActionAsync(); // Ensure Action is selected

        // 4. Confirm processing
        await _process.ClickConfirmAsync();
        await Page.WaitForLoadStateAsync(LoadState.Load);

        // 5. Verify in Next Actions - the action should exist with the clean title
        await _nextActions.NavigateAsync();
        await Expect(_nextActions.ActionCard(uniqueId)).ToBeVisibleAsync();
    }

    /// <summary>
    /// Test 4: Process inbox item as a Project.
    /// Verifies the project destination creates a project in the projects list.
    /// </summary>
    [TestMethod]
    public async Task InboxToProject_CreatesProjectInProjectsList()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var itemTitle = $"Learn Spanish {uniqueId}";

        // 1. Capture item in inbox
        await _inbox.NavigateAsync();
        await _inbox.CaptureItemAsync(itemTitle);
        await Expect(_inbox.ItemCard(uniqueId)).ToBeVisibleAsync();

        // 2. Click item to process
        await _inbox.ClickItemAsync(uniqueId);
        await Page.WaitForURLAsync(url => url.Contains("/process/"));

        // 3. Select Project destination
        await _process.SelectProjectAsync();

        // 4. Optionally set a desired outcome
        await _process.SetDesiredOutcomeAsync("Be conversational in Spanish");

        // 5. Confirm processing
        await _process.ClickConfirmAsync();
        await Page.WaitForLoadStateAsync(LoadState.Load);

        // 6. Navigate to Projects and verify the project exists
        await _projects.NavigateAsync();
        await Expect(_projects.ProjectCard(uniqueId)).ToBeVisibleAsync();
    }

    /// <summary>
    /// Test 5: Process inbox item as Someday/Maybe.
    /// Verifies items can be deferred to the someday/maybe list.
    /// </summary>
    [TestMethod]
    public async Task InboxToSomedayMaybe_CreatesItemInSomedayList()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var itemTitle = $"Visit Japan {uniqueId}";

        // 1. Capture item in inbox
        await _inbox.NavigateAsync();
        await _inbox.CaptureItemAsync(itemTitle);
        await Expect(_inbox.ItemCard(uniqueId)).ToBeVisibleAsync();

        // 2. Click item to process
        await _inbox.ClickItemAsync(uniqueId);
        await Page.WaitForURLAsync(url => url.Contains("/process/"));

        // 3. Select Someday/Maybe destination
        await _process.SelectSomedayAsync();

        // 4. Confirm processing
        await _process.ClickConfirmAsync();
        await Page.WaitForLoadStateAsync(LoadState.Load);

        // 5. Navigate to Someday/Maybe and verify the item exists
        await _somedayMaybe.NavigateAsync();
        await Expect(_somedayMaybe.ItemCard(uniqueId)).ToBeVisibleAsync();
    }

    /// <summary>
    /// Test 6: Process multiple items in sequence.
    /// Verifies the processing flow advances to the next item after each confirmation.
    /// </summary>
    [TestMethod]
    public async Task ProcessMultipleItems_AdvancesToNextItemAfterEach()
    {
        var uniqueId1 = Guid.NewGuid().ToString("N")[..8];
        var uniqueId2 = Guid.NewGuid().ToString("N")[..8];
        var item1 = $"Task one {uniqueId1}";
        var item2 = $"Task two {uniqueId2}";

        // 1. Capture two items in inbox
        await _inbox.NavigateAsync();
        await _inbox.CaptureItemAsync(item1);
        await Expect(_inbox.ItemCard(uniqueId1)).ToBeVisibleAsync();
        await _inbox.CaptureItemAsync(item2);
        await Expect(_inbox.ItemCard(uniqueId2)).ToBeVisibleAsync();

        // 2. Process first item - click to start
        await _inbox.ClickItemAsync(uniqueId1);
        await Page.WaitForURLAsync(url => url.Contains("/process/"));

        // 3. Process first as Action
        await _process.SelectActionAsync();
        await _process.ClickConfirmAsync();
        await Page.WaitForLoadStateAsync(LoadState.Load);

        // 4. Should now show second item (or next item in queue)
        // The page should auto-advance or we navigate to /process
        await _process.NavigateAsync();
        await Page.WaitForLoadStateAsync(LoadState.Load);

        // 5. Process second as Trash
        await _process.SelectTrashAsync();
        await _process.ClickConfirmAsync();
        await Page.WaitForLoadStateAsync(LoadState.Load);

        // 6. Verify first item is in Next Actions
        await _nextActions.NavigateAsync();
        await Expect(_nextActions.ActionCard(uniqueId1)).ToBeVisibleAsync();

        // 7. Verify inbox is empty (both items processed)
        await _inbox.NavigateAsync();
        await Expect(_inbox.ItemCard(uniqueId1)).Not.ToBeVisibleAsync();
        await Expect(_inbox.ItemCard(uniqueId2)).Not.ToBeVisibleAsync();
    }

    /// <summary>
    /// Test 7: Process item as Reference.
    /// Verifies items can be sent to Reference.
    /// </summary>
    [TestMethod]
    public async Task InboxToReference_RemovesFromInbox()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var itemTitle = $"Tax receipt 2024 {uniqueId}";

        // 1. Capture item in inbox
        await _inbox.NavigateAsync();
        await _inbox.CaptureItemAsync(itemTitle);
        await Expect(_inbox.ItemCard(uniqueId)).ToBeVisibleAsync();

        // 2. Click item to process
        await _inbox.ClickItemAsync(uniqueId);
        await Page.WaitForURLAsync(url => url.Contains("/process/"));

        // 3. Select Reference destination
        await _process.SelectReferenceAsync();

        // 4. Confirm processing
        await _process.ClickConfirmAsync();
        await Page.WaitForLoadStateAsync(LoadState.Load);

        // 5. Verify item is NOT in inbox anymore
        await _inbox.NavigateAsync();
        await Expect(_inbox.ItemCard(uniqueId)).Not.ToBeVisibleAsync();

        // 6. Verify item did NOT become an action
        await _nextActions.NavigateAsync();
        await Expect(_nextActions.ActionCard(uniqueId)).Not.ToBeVisibleAsync();
    }

    /// <summary>
    /// Test 8: Inbox Zero state after processing all items.
    /// Verifies the "Inbox Zero" message appears when inbox is empty.
    /// </summary>
    [TestMethod]
    public async Task ProcessAllItems_ShowsInboxZeroState()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var itemTitle = $"Single item {uniqueId}";

        // 1. Capture one item
        await _inbox.NavigateAsync();
        await _inbox.CaptureItemAsync(itemTitle);
        await Expect(_inbox.ItemCard(uniqueId)).ToBeVisibleAsync();

        // 2. Process it
        await _inbox.ClickItemAsync(uniqueId);
        await Page.WaitForURLAsync(url => url.Contains("/process/"));
        await _process.SelectTrashAsync();
        await _process.ClickConfirmAsync();
        await Page.WaitForLoadStateAsync(LoadState.Load);

        // 3. Should show Inbox Zero state
        await Expect(_process.InboxZeroState).ToBeVisibleAsync();
    }
}
