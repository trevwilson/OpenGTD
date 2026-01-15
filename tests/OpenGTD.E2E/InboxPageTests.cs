using FluentAssertions;
using Microsoft.Playwright;
using OpenGTD.E2E.Pages;

namespace OpenGTD.E2E;

/// <summary>
/// E2E tests for the Inbox page.
/// </summary>
[TestClass]
public class InboxPageTests : TracingPageTest
{
    private static GtdAppFixture _fixture = null!;
    private InboxPage _inbox = null!;
    private ProcessPage _process = null!;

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
        _inbox = new InboxPage(Page, _fixture.BaseUrl);
        _process = new ProcessPage(Page, _fixture.BaseUrl);
    }

    [TestCleanup]
    public async Task Cleanup()
    {
        await StopTracingAsync();
        await Page.CloseAsync();
    }

    [TestMethod]
    public async Task InboxPage_NavigatesSuccessfully()
    {
        // Act
        await _inbox.NavigateAsync();

        // Assert - correct page and primary UI are present
        await Expect(_inbox.Header).ToBeVisibleAsync();
        await Expect(_inbox.QuickCaptureInput).ToBeVisibleAsync();
        Page.Url.Should().Contain("/#/inbox");
    }

    [TestMethod]
    public async Task QuickCapture_AddsItemToInboxList()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var itemTitle = $"Inbox item {uniqueId}";

        await _inbox.NavigateAsync();
        await _inbox.CaptureItemAsync(itemTitle);

        await Expect(_inbox.ItemCard(uniqueId)).ToBeVisibleAsync();
    }

    [TestMethod]
    public async Task SearchFiltersInboxItems()
    {
        var uniqueId1 = Guid.NewGuid().ToString("N")[..8];
        var uniqueId2 = Guid.NewGuid().ToString("N")[..8];
        var item1 = $"Searchable item {uniqueId1}";
        var item2 = $"Other item {uniqueId2}";

        await _inbox.NavigateAsync();
        await _inbox.CaptureItemAsync(item1);
        await _inbox.CaptureItemAsync(item2);

        await _inbox.SearchInput.FillAsync(uniqueId1);

        await Expect(_inbox.ItemCard(uniqueId1)).ToBeVisibleAsync();
        await Expect(_inbox.ItemCard(uniqueId2)).Not.ToBeVisibleAsync();
    }

    [TestMethod]
    public async Task ProcessAll_NavigatesToProcessQueue()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var itemTitle = $"Process all {uniqueId}";

        await _inbox.NavigateAsync();
        await _inbox.CaptureItemAsync(itemTitle);

        await Expect(_inbox.ProcessAllButton).ToBeVisibleAsync();
        await _inbox.ProcessAllButton.ClickAsync();

        await Page.WaitForURLAsync(url => url.Contains("/#/process"));
        await Expect(_process.ItemTitle).ToContainTextAsync(uniqueId);
    }

    [TestMethod]
    public async Task ClickingInboxItem_NavigatesToProcessPage()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var itemTitle = $"Click to process {uniqueId}";

        await _inbox.NavigateAsync();
        await _inbox.CaptureItemAsync(itemTitle);

        await _inbox.ClickItemAsync(uniqueId);

        Page.Url.Should().Contain("/#/process/");
        await Expect(_process.ItemTitle).ToContainTextAsync(uniqueId);
    }
}
