using System.Diagnostics;
using Microsoft.Playwright;

namespace GTDApp.E2E.Pages;

/// <summary>
/// Shared helper for Blazor Server page navigation.
/// Handles SignalR circuit connection timing without relying on NetworkIdle.
/// </summary>
public static class BlazorPageHelper
{
    /// <summary>
    /// Navigates to a URL and waits for Blazor to be ready.
    /// Uses Load state (not NetworkIdle) since SignalR keeps connection active.
    /// </summary>
    public static async Task NavigateAndWaitForBlazorAsync(IPage page, string url, ILocator? readyIndicator = null)
    {
        var sw = Stopwatch.StartNew();

        await page.GotoAsync(url);

        // Wait for DOM to be ready - don't use NetworkIdle with Blazor Server
        await page.WaitForLoadStateAsync(LoadState.Load);

        // Wait for Blazor circuit with better detection
        await WaitForBlazorCircuitAsync(page);

        // If a specific element indicates page is ready, wait for it
        if (readyIndicator != null)
        {
            await readyIndicator.WaitForAsync(new() { Timeout = 5000 });
        }

        Console.WriteLine($"[Nav] NavigateAndWaitForBlazorAsync to {url}: {sw.ElapsedMilliseconds}ms");
    }

    /// <summary>
    /// Waits for Blazor SignalR circuit to be established.
    /// Uses multiple indicators to detect when the app is truly interactive.
    /// </summary>
    public static async Task WaitForBlazorCircuitAsync(IPage page, int timeoutMs = 10000)
    {
        var startTime = DateTime.UtcNow;
        var endTime = startTime.AddMilliseconds(timeoutMs);

        while (DateTime.UtcNow < endTime)
        {
            var isReady = await page.EvaluateAsync<bool>(@"
                () => {
                    // Check if Blazor is loaded
                    if (typeof Blazor === 'undefined') return false;

                    // Check if internal APIs are available (circuit connected)
                    if (!Blazor._internal?.navigationManager) return false;

                    // Check if there's an active circuit by looking for the reconnect UI state
                    // When connected, there's no reconnect overlay
                    const reconnectModal = document.getElementById('components-reconnect-modal');
                    if (reconnectModal && reconnectModal.style.display !== 'none') return false;

                    return true;
                }
            ");

            if (isReady)
                return;

            await page.WaitForTimeoutAsync(50); // Poll faster
        }

        // Don't throw - just warn. Sometimes the checks pass but slowly
        Console.WriteLine($"[E2E WARNING] Blazor circuit check timed out after {timeoutMs}ms");
    }
}
