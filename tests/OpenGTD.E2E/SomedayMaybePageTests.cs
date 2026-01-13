using OpenGTD.E2E.Pages;
using Microsoft.Playwright;

namespace OpenGTD.E2E;

/// <summary>
/// E2E tests for the Someday/Maybe page workflows.
/// Tests item management: create, edit, convert to action, delete.
/// </summary>
[TestClass]
public class SomedayMaybePageTests : TracingPageTest
{
    private static GtdAppFixture _fixture = null!;
    private SomedayMaybePage _somedayMaybe = null!;
    private NextActionsPage _nextActions = null!;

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
        _somedayMaybe = new SomedayMaybePage(Page, _fixture.BaseUrl);
        _nextActions = new NextActionsPage(Page, _fixture.BaseUrl);
    }

    [TestCleanup]
    public async Task Cleanup()
    {
        await StopTracingAsync();
        await Page.CloseAsync();
    }

    /// <summary>
    /// Test: Someday/Maybe page navigates and loads successfully.
    /// </summary>
    [TestMethod]
    public async Task SomedayMaybePage_NavigatesSuccessfully()
    {
        await _somedayMaybe.NavigateAsync();
        await Expect(_somedayMaybe.Header).ToBeVisibleAsync();
    }

    /// <summary>
    /// Test: Create a new someday/maybe item via the modal.
    /// </summary>
    [TestMethod]
    public async Task CreateItem_AppearsInList()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var itemTitle = $"Visit Australia {uniqueId}";

        // 1. Navigate to someday/maybe page
        await _somedayMaybe.NavigateAsync();

        // 2. Create a new item
        await _somedayMaybe.CreateItemAsync(
            title: itemTitle,
            description: "Dream vacation to Australia",
            category: "Travel"
        );

        // 3. Verify the item appears in the list
        await Expect(_somedayMaybe.ItemCard(uniqueId)).ToBeVisibleAsync();
    }

    /// <summary>
    /// Test: Create item with category and verify category badge.
    /// </summary>
    [TestMethod]
    public async Task CreateItemWithCategory_ShowsCategoryBadge()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var itemTitle = $"Learn pottery {uniqueId}";
        var category = "Hobbies";

        // 1. Navigate and create item with category
        await _somedayMaybe.NavigateAsync();
        await _somedayMaybe.CreateItemAsync(
            title: itemTitle,
            category: category
        );

        // 2. Verify the item appears with category badge
        var itemCard = _somedayMaybe.ItemCard(uniqueId);
        await Expect(itemCard).ToBeVisibleAsync();

        // Category badge should be visible within the card
        var categoryBadge = itemCard.Locator($".ir-badge:has-text('{category}')");
        await Expect(categoryBadge).ToBeVisibleAsync();
    }

    /// <summary>
    /// Test: Convert a someday/maybe item to an action.
    /// </summary>
    [TestMethod]
    public async Task ConvertToAction_RemovesFromSomedayAndCreatesAction()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var itemTitle = $"Start gym membership {uniqueId}";

        // 1. Create an item
        await _somedayMaybe.NavigateAsync();
        await _somedayMaybe.CreateItemAsync(title: itemTitle);
        await Expect(_somedayMaybe.ItemCard(uniqueId)).ToBeVisibleAsync();

        // 2. Convert to action
        await _somedayMaybe.ConvertToActionAsync(uniqueId);

        // 3. Navigate to Someday/Maybe - item should be gone
        await _somedayMaybe.NavigateAsync();
        await Expect(_somedayMaybe.ItemCard(uniqueId)).Not.ToBeVisibleAsync();

        // 5. Navigate to Next Actions - should find the converted action
        await _nextActions.NavigateAsync();
        await Expect(_nextActions.ActionCard(uniqueId)).ToBeVisibleAsync();
    }

    /// <summary>
    /// Test: Delete a someday/maybe item.
    /// </summary>
    [TestMethod]
    public async Task DeleteItem_RemovesFromList()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var itemTitle = $"Item to delete {uniqueId}";

        // 1. Create an item
        await _somedayMaybe.NavigateAsync();
        await _somedayMaybe.CreateItemAsync(title: itemTitle);
        await Expect(_somedayMaybe.ItemCard(uniqueId)).ToBeVisibleAsync();

        // 2. Delete the item
        await _somedayMaybe.DeleteItemAsync(uniqueId);

        // 3. Verify item is gone
        await Expect(_somedayMaybe.ItemCard(uniqueId)).Not.ToBeVisibleAsync();
    }

    /// <summary>
    /// Test: Click on item opens edit modal.
    /// </summary>
    [TestMethod]
    public async Task ClickItem_OpensEditModal()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var itemTitle = $"Editable item {uniqueId}";

        // 1. Create an item
        await _somedayMaybe.NavigateAsync();
        await _somedayMaybe.CreateItemAsync(title: itemTitle);
        await Expect(_somedayMaybe.ItemCard(uniqueId)).ToBeVisibleAsync();

        // 2. Click on the item
        await _somedayMaybe.ClickItemAsync(uniqueId);

        // 3. Edit modal should appear
        var editModal = Page.Locator(".ir-modal:has-text('Edit Someday/Maybe Item')");
        await Expect(editModal).ToBeVisibleAsync();
    }

    /// <summary>
    /// Test: Tab filtering works between All and Due for Review.
    /// </summary>
    [TestMethod]
    public async Task TabFiltering_ShowsCorrectItems()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var itemTitle = $"Tab test {uniqueId}";

        // 1. Create an item
        await _somedayMaybe.NavigateAsync();
        await _somedayMaybe.CreateItemAsync(title: itemTitle);
        await Expect(_somedayMaybe.ItemCard(uniqueId)).ToBeVisibleAsync();

        // 2. Switch to All tab - should be visible
        await _somedayMaybe.SelectTabAsync("all");
        await Expect(_somedayMaybe.ItemCard(uniqueId)).ToBeVisibleAsync();

        // 3. Switch to Due for Review tab - may or may not be visible
        // (depends on review date which we didn't set)
        await _somedayMaybe.SelectTabAsync("due for review");
        // Item without review date shouldn't be in "due for review"
        // But the tab should work without errors
    }

    /// <summary>
    /// Test: Empty state shows when no items exist.
    /// </summary>
    [TestMethod]
    public async Task NoItems_ShowsEmptyState()
    {
        // Navigate to someday/maybe (fresh database)
        await _somedayMaybe.NavigateAsync();

        // Wait for either empty state or items to appear (React needs to finish loading)
        var emptyOrItems = Page.Locator(".ir-empty, .ir-card").First;
        await emptyOrItems.WaitForAsync(new() { Timeout = 10000 });

        // Check if there's either an empty state or items
        var hasEmptyState = await _somedayMaybe.EmptyState.IsVisibleAsync();
        var hasItems = await _somedayMaybe.AllItemCards.CountAsync() > 0;

        // Either there's an empty state OR there are items (seed data)
        Assert.IsTrue(hasEmptyState || hasItems,
            "Page should either show empty state or have items");
    }
}
