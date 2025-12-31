using FluentAssertions;
using Microsoft.Playwright;
using Microsoft.Playwright.MSTest;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GTDApp.E2E;

/// <summary>
/// E2E tests for the Inbox page.
/// </summary>
[TestClass]
public class InboxPageTests : PageTest
{
    [TestMethod]
    public async Task InboxPage_NavigatesSuccessfully()
    {
        // Act
        await Page.GotoAsync($"{TestSetup.BaseUrl}/inbox");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Assert - page should have loaded and contain expected content
        var title = await Page.TitleAsync();
        title.Should().Contain("GTD");

        // The inbox page should be visible (using Playwright's built-in assertion)
        await Expect(Page.Locator("body")).ToBeVisibleAsync();
    }
}
