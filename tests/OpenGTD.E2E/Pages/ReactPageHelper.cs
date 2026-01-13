using System.Diagnostics;
using Microsoft.Playwright;

namespace OpenGTD.E2E.Pages;

/// <summary>
/// Shared helper for React SPA page navigation.
/// Much simpler than Blazor - just wait for DOM content loaded.
/// </summary>
public static class ReactPageHelper
{
    /// <summary>
    /// Navigates to a URL and waits for the page to be ready.
    /// React apps don't need SignalR circuit detection like Blazor.
    /// Adds ?e2e=true parameter to enable E2E test mode in the React app.
    /// </summary>
    public static async Task NavigateAndWaitAsync(IPage page, string url, ILocator? readyIndicator = null)
    {
        var sw = Stopwatch.StartNew();

        // Add e2e=true parameter to enable test mode (disables PowerSync sync)
        var testUrl = AddE2EParameter(url);
        await page.GotoAsync(testUrl);

        // Wait for DOM to be ready
        await page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        // If a specific element indicates page is ready, wait for it
        if (readyIndicator != null)
        {
            await readyIndicator.WaitForAsync(new() { Timeout = 10000 });
        }

        Console.WriteLine($"[Nav] NavigateAndWaitAsync to {testUrl}: {sw.ElapsedMilliseconds}ms");
    }

    /// <summary>
    /// Adds the e2e=true parameter to a URL with hash router support.
    /// Example: http://localhost/#/inbox -> http://localhost/#/inbox?e2e=true
    /// </summary>
    private static string AddE2EParameter(string url)
    {
        var hashIndex = url.IndexOf('#');
        if (hashIndex == -1)
        {
            // No hash, add to regular query string
            return url.Contains('?') ? $"{url}&e2e=true" : $"{url}?e2e=true";
        }

        // Has hash router path - add param after hash path
        var beforeHash = url[..hashIndex];
        var afterHash = url[hashIndex..];

        // Check if hash part already has query params
        return afterHash.Contains('?')
            ? $"{beforeHash}{afterHash}&e2e=true"
            : $"{beforeHash}{afterHash}?e2e=true";
    }

    /// <summary>
    /// Waits for navigation to complete to a specific path.
    /// With HashRouter, paths are like "/#/inbox" so we check for contains.
    /// </summary>
    public static async Task WaitForNavigationAsync(IPage page, string expectedPath)
    {
        await page.WaitForURLAsync(url => url.Contains(expectedPath), new() { Timeout = 10000 });
        await page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
    }
}
