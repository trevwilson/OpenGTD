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
    /// Clicks a button after waiting for it to be enabled.
    /// Use for buttons that depend on form state (Save, Confirm, Create, Delete, etc.)
    /// since Blazor's SignalR state updates may not be immediate.
    /// </summary>
    public static async Task ClickWhenEnabledAsync(this ILocator button, int timeoutMs = 5000)
    {
        // Wait for button to exist and be visible
        await button.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = timeoutMs });

        // Poll until button is enabled (Blazor state propagation via SignalR)
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (DateTime.UtcNow < deadline)
        {
            if (!await button.IsDisabledAsync())
            {
                await button.ClickAsync();
                return;
            }
            await Task.Delay(50);
        }

        // Final attempt - will throw if still disabled
        await button.ClickAsync();
    }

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
    /// Uses WaitForFunctionAsync to poll without explicit timeouts.
    /// </summary>
    public static async Task WaitForBlazorCircuitAsync(IPage page, int timeoutMs = 10000)
    {
        try
        {
            await page.WaitForFunctionAsync(@"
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
            ", new PageWaitForFunctionOptions { Timeout = timeoutMs, PollingInterval = 50 });
        }
        catch (TimeoutException)
        {
            // Don't throw - just warn. Sometimes the checks pass but slowly
            Console.WriteLine($"[E2E WARNING] Blazor circuit check timed out after {timeoutMs}ms");
        }
    }
}
