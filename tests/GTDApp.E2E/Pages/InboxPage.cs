using Microsoft.Playwright;

namespace GTDApp.E2E.Pages;

/// <summary>
/// Page helper for /inbox - keeps selectors in one place without over-abstracting behavior.
/// </summary>
public class InboxPage
{
    private readonly IPage _page;
    private readonly string _baseUrl;

    public InboxPage(IPage page, string baseUrl)
    {
        _page = page;
        _baseUrl = baseUrl;
    }

    // Selectors - the main value of this class
    public ILocator QuickCaptureInput => _page.Locator("input[placeholder*='Quick capture']");
    public ILocator AddButton => _page.Locator("button:has-text('Add')");
    public ILocator ProcessAllButton => _page.Locator("button:has-text('Process All')");
    public ILocator EmptyState => _page.Locator("text=Inbox Zero");

    public ILocator ItemCard(string titleFragment) =>
        _page.Locator($".ir-inbox-card:has-text('{titleFragment}')");

    public ILocator ItemCount => _page.Locator(".ir-header-subtitle");

    // Navigation
    public async Task NavigateAsync()
    {
        await _page.GotoAsync($"{_baseUrl}/inbox");
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Wait for Blazor Server hydration - the page prerenders as static HTML,
        // then SignalR connects and event handlers are bound.
        var inboxTitle = _page.Locator("h1:has-text('Inbox'), .ir-header-title:has-text('Inbox')");
        try
        {
            await inboxTitle.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10000 });
        }
        catch (TimeoutException)
        {
            await _page.ScreenshotAsync(new() { Path = $"/tmp/e2e-nav-debug-{DateTime.Now:HHmmss}.png" });
            throw;
        }

        // Wait for Blazor SignalR circuit to be established
        await WaitForBlazorCircuitAsync();
    }

    /// <summary>
    /// Waits for Blazor's SignalR circuit to be connected.
    /// Essential because prerendered HTML has no event handlers until the circuit connects.
    /// </summary>
    private async Task WaitForBlazorCircuitAsync()
    {
        const int maxAttempts = 50; // 5 seconds total
        for (int i = 0; i < maxAttempts; i++)
        {
            var status = await _page.EvaluateAsync<string>(@"
                () => {
                    if (typeof Blazor === 'undefined') return 'no-blazor';
                    if (!Blazor._internal) return 'no-internal';
                    if (!Blazor._internal.navigationManager) return 'no-navmanager';
                    return 'connected';
                }
            ");

            if (status == "connected")
                return;

            await _page.WaitForTimeoutAsync(100);
        }

        Console.WriteLine("[E2E WARNING] Blazor circuit connection check timed out");
    }

    // Simple actions - thin wrappers, not behavioral abstractions
    public async Task TypeInCaptureAsync(string text)
    {
        // Click to focus the input
        await QuickCaptureInput.ClickAsync();

        // Use JavaScript to set value and dispatch events that Blazor listens for
        // Blazor Server intercepts DOM events and sends them over SignalR
        await _page.EvaluateAsync(@"
            (text) => {
                const input = document.querySelector('.ir-autocomplete-wrapper input');
                if (!input) throw new Error('Input not found');

                input.value = text;

                // Dispatch input event - Blazor listens for this
                const inputEvent = new InputEvent('input', {
                    bubbles: true,
                    cancelable: true,
                    data: text,
                    inputType: 'insertText'
                });
                input.dispatchEvent(inputEvent);

                // Also dispatch change event
                const changeEvent = new Event('change', { bubbles: true });
                input.dispatchEvent(changeEvent);
            }
        ", text);

        // Give Blazor time to process the SignalR message
        await _page.WaitForTimeoutAsync(500);
    }

    public async Task SubmitCaptureAsync()
    {
        // Press Escape first to close any autocomplete dropdown
        // Without this, Enter would select from dropdown instead of submitting
        await QuickCaptureInput.PressAsync("Escape");
        await _page.WaitForTimeoutAsync(100);

        // Press Enter to submit - the InboxAutocompleteInput has OnEnter callback
        await QuickCaptureInput.PressAsync("Enter");

        // Wait for the item to appear in the list
        await _page.WaitForTimeoutAsync(500);
    }

    /// <summary>
    /// Captures an item in the inbox and waits for it to appear.
    /// </summary>
    /// <param name="text">The text to capture</param>
    /// <param name="searchFragment">Optional fragment to search for. If null, extracts unique ID from text.</param>
    public async Task CaptureItemAsync(string text, string? searchFragment = null)
    {
        await TypeInCaptureAsync(text);
        await SubmitCaptureAsync();

        // Determine what to search for - prefer the unique fragment if provided
        var searchTerm = searchFragment ?? ExtractUniqueFragment(text);

        try
        {
            await ItemCard(searchTerm).WaitForAsync(new() { Timeout = 5000 });
        }
        catch (TimeoutException)
        {
            // Take screenshot on failure for debugging
            await _page.ScreenshotAsync(new() { Path = $"/tmp/e2e-capture-failed-{DateTime.Now:HHmmss}.png" });
            Console.WriteLine($"[E2E] Failed to find item card containing: '{searchTerm}'");
            throw;
        }
    }

    /// <summary>
    /// Extracts a unique fragment from the text for searching.
    /// Prefers alphanumeric sequences that look like GUIDs or unique IDs.
    /// </summary>
    private static string ExtractUniqueFragment(string text)
    {
        var parts = text.Split(' ');
        foreach (var part in parts)
        {
            // Skip metadata tokens
            if (part.StartsWith('@') || part.StartsWith('!') || part.StartsWith('+') || part.StartsWith('#') || part.StartsWith('~'))
                continue;

            // If it looks like a GUID/unique ID (mostly alphanumeric, 8+ chars)
            if (part.Length >= 8 && part.All(char.IsLetterOrDigit))
                return part;
        }

        return parts[0];
    }

    public async Task ClickItemAsync(string titleFragment)
    {
        await ItemCard(titleFragment).ClickAsync();
    }
}
