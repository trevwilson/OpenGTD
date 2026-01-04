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
    public ILocator AutocompleteDropdown => _page.Locator(".ir-autocomplete-dropdown");
    public ILocator AddButton => _page.Locator("button:has-text('Add')");
    public ILocator ProcessAllButton => _page.Locator("button:has-text('Process All')");
    public ILocator EmptyState => _page.Locator("text=Inbox Zero");
    public ILocator AllItemCards => _page.Locator(".ir-inbox-card");

    public ILocator ItemCard(string titleFragment) =>
        _page.Locator($".ir-inbox-card:has-text('{titleFragment}')");

    public ILocator ItemCount => _page.Locator(".ir-header-subtitle");

    // Navigation
    public async Task NavigateAsync()
    {
        var inboxTitle = _page.Locator("h1:has-text('Inbox'), .ir-header-title:has-text('Inbox')");
        await BlazorPageHelper.NavigateAndWaitForBlazorAsync(_page, $"{_baseUrl}/inbox", inboxTitle);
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
        // No explicit wait needed - SubmitCaptureAsync clicks the Add button,
        // and Playwright's actionability checks wait for it to be enabled
    }

    public async Task SubmitCaptureAsync()
    {
        // Press Escape first to close any autocomplete dropdown that might intercept the click
        await QuickCaptureInput.PressAsync("Escape");

        // Click the Add button - Playwright's actionability checks will wait for it
        // to be visible, stable, and enabled before clicking
        await AddButton.ClickAsync();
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

    /// <summary>
    /// Clicks an inbox item and waits for navigation to /process.
    /// </summary>
    public async Task ClickItemAsync(string titleFragment)
    {
        await ItemCard(titleFragment).ClickAsync();
        // Wait for the process page header to appear (more reliable than URL for Blazor SPA navigation)
        await _page.Locator("h1:has-text('Process Inbox'), .ir-header-title:has-text('Process')").WaitForAsync(new() { Timeout = 10000 });
    }
}
