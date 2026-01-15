using Microsoft.Playwright;

namespace OpenGTD.E2E.Pages;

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
    public ILocator Header => _page.Locator(".ir-page-title:has-text('Inbox')");
    public ILocator QuickCaptureInput => _page.Locator("input[placeholder*='Quick capture']");
    public ILocator SearchInput => _page.Locator("input[placeholder='Search inbox...']");
    public ILocator AutocompleteDropdown => _page.Locator(".ir-autocomplete-dropdown");
    public ILocator AddButton => _page.Locator("button:has-text('Add')");
    public ILocator ProcessAllButton => _page.Locator("button:has-text('Process All')");
    public ILocator EmptyState => _page.Locator("text=Inbox Zero");
    public ILocator AllItemCards => _page.Locator(".ir-inbox-card");

    public ILocator ItemCard(string titleFragment) =>
        _page.Locator($".ir-inbox-card:has-text('{titleFragment}')");

    public ILocator ItemCount => _page.Locator(".ir-page-subtitle");

    // Navigation
    public async Task NavigateAsync()
    {
        var inboxTitle = _page.Locator("h1:has-text('Inbox'), .ir-header-title:has-text('Inbox')");
        await ReactPageHelper.NavigateAndWaitAsync(_page, $"{_baseUrl}/#/inbox", inboxTitle);

        // Wait for the quick capture input to be ready (indicates React + PowerSync initialized)
        await QuickCaptureInput.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });
    }

    // Simple actions - thin wrappers, not behavioral abstractions
    public async Task TypeInCaptureAsync(string text)
    {
        // Wait for input to be ready
        await QuickCaptureInput.WaitForAsync(new() { State = WaitForSelectorState.Visible });

        // Focus the input by clicking
        await QuickCaptureInput.ClickAsync();
        await _page.WaitForTimeoutAsync(50);

        // Clear any existing text and fill with new text
        await QuickCaptureInput.ClearAsync();
        await QuickCaptureInput.FillAsync(text);
        await _page.WaitForTimeoutAsync(100);
    }

    public async Task SubmitCaptureAsync()
    {
        // Note: Don't press Escape - it clears the input in React!
        await _page.WaitForTimeoutAsync(100);

        // Wait for the Add button to be enabled
        await _page.WaitForFunctionAsync(
            "() => { const btns = document.querySelectorAll('button'); for (const btn of btns) { if (btn.textContent.includes('Add') && !btn.disabled) return true; } return false; }",
            new PageWaitForFunctionOptions { Timeout = 5000 }
        );

        // Click the Add button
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
        await ItemCard(searchTerm).WaitForAsync(new() { Timeout = 5000 });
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
        // Wait for the process page header to appear
        await _page.Locator("h1:has-text('Process Inbox'), h1.ir-page-title:has-text('Process')").WaitForAsync(new() { Timeout = 10000 });
    }
}
