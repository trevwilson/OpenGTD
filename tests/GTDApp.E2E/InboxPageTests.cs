using FluentAssertions;
using Microsoft.Playwright;
using Microsoft.Playwright.MSTest;

namespace GTDApp.E2E;

/// <summary>
/// E2E tests for the Inbox page.
/// </summary>
[TestClass]
public class InboxPageTests : PageTest
{
    private GtdAppFixture _fixture = null!;

    [TestInitialize]
    public async Task Setup()
    {
        _fixture = new GtdAppFixture();
        await _fixture.StartAsync();
        Page.SetDefaultTimeout(10000);
    }

    [TestCleanup]
    public async Task Cleanup()
    {
        await Page.CloseAsync();  // Close browser page first, dropping SignalR connection
        await _fixture.DisposeAsync();
    }

    [TestMethod]
    public async Task InboxPage_NavigatesSuccessfully()
    {
        // Act
        await Page.GotoAsync($"{_fixture.BaseUrl}/inbox");
        await Page.WaitForLoadStateAsync(LoadState.Load);

        // Assert - page should have loaded and contain expected content
        var title = await Page.TitleAsync();
        title.Should().Contain("GTD");

        // The inbox page should be visible (using Playwright's built-in assertion)
        await Expect(Page.Locator("body")).ToBeVisibleAsync();
    }
}
