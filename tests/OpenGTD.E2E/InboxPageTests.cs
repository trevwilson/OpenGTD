using FluentAssertions;
using Microsoft.Playwright;

namespace OpenGTD.E2E;

/// <summary>
/// E2E tests for the Inbox page.
/// </summary>
[TestClass]
public class InboxPageTests : TracingPageTest
{
    private static GtdAppFixture _fixture = null!;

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
        // Act - React uses HashRouter, so URLs are /#/inbox
        await Page.GotoAsync($"{_fixture.BaseUrl}/#/inbox");
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        // Assert - page should have loaded and contain expected content
        var title = await Page.TitleAsync();
        title.Should().Contain("GTD");

        // The inbox page should be visible (using Playwright's built-in assertion)
        await Expect(Page.Locator("body")).ToBeVisibleAsync();
    }
}
