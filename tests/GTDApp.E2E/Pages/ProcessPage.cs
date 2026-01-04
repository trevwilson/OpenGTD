using Microsoft.Playwright;

namespace GTDApp.E2E.Pages;

/// <summary>
/// Page helper for /process - keeps selectors in one place.
/// </summary>
public class ProcessPage
{
    private readonly IPage _page;
    private readonly string _baseUrl;

    public ProcessPage(IPage page, string baseUrl)
    {
        _page = page;
        _baseUrl = baseUrl;
    }

    // Destination buttons
    public ILocator ActionButton => _page.Locator("button.ir-process-dest:has-text('Action')");
    public ILocator ProjectButton => _page.Locator("button.ir-process-dest:has-text('Project')");
    public ILocator DelegateButton => _page.Locator("button.ir-process-dest:has-text('Delegate')");
    public ILocator ReferenceButton => _page.Locator("button.ir-process-dest:has-text('Reference')");
    public ILocator SomedayButton => _page.Locator("button.ir-process-dest:has-text('Someday')");
    public ILocator TrashButton => _page.Locator("button.ir-process-dest:has-text('Trash')");

    // Confirm button
    public ILocator ConfirmButton => _page.Locator("button:has-text('Confirm')");

    // Item display
    public ILocator ItemTitle => _page.Locator(".ir-inline-text-display, .ir-inline-text-input");

    // Empty state (inbox zero)
    public ILocator InboxZeroState => _page.Locator("text=Inbox Zero");

    // Context dropdown (for verifying metadata was applied)
    public ILocator ContextDropdown => _page.Locator(".ir-process-field:has-text('Context') .ir-rich-select");
    public ILocator ContextValue => _page.Locator(".ir-process-field:has-text('Context') .ir-rich-select-display");

    // Priority dropdown
    public ILocator PriorityDropdown => _page.Locator(".ir-process-field:has-text('Priority') .ir-select");
    public ILocator PriorityValue => _page.Locator(".ir-process-field:has-text('Priority') select");

    // Project-specific fields
    public ILocator DesiredOutcomeInput => _page.Locator("#desired-outcome-input");
    public ILocator InitialActionInput => _page.Locator("#initial-action-input");

    // Navigation
    public async Task NavigateAsync()
    {
        await BlazorPageHelper.NavigateAndWaitForBlazorAsync(_page, $"{_baseUrl}/process");
    }

    public async Task NavigateToItemAsync(int itemId)
    {
        await BlazorPageHelper.NavigateAndWaitForBlazorAsync(_page, $"{_baseUrl}/process/{itemId}");
    }

    // Destination selection - clicks button and waits for Confirm to become enabled
    public async Task SelectActionAsync() => await SelectDestinationAsync(ActionButton);
    public async Task SelectProjectAsync() => await SelectDestinationAsync(ProjectButton);
    public async Task SelectDelegateAsync() => await SelectDestinationAsync(DelegateButton);
    public async Task SelectReferenceAsync() => await SelectDestinationAsync(ReferenceButton);
    public async Task SelectSomedayAsync() => await SelectDestinationAsync(SomedayButton);
    public async Task SelectTrashAsync() => await SelectDestinationAsync(TrashButton);

    private async Task SelectDestinationAsync(ILocator button)
    {
        await button.ClickAsync();
        // Wait for Confirm button to become enabled (SignalR state update complete)
        await _page.WaitForFunctionAsync(
            @"() => {
                const buttons = [...document.querySelectorAll('button')];
                const confirm = buttons.find(b => b.textContent.includes('Confirm'));
                return confirm && !confirm.disabled;
            }",
            new PageWaitForFunctionOptions { Timeout = 5000 }
        );
    }
    /// <summary>
    /// Clicks Confirm and waits for processing to complete.
    /// After processing, the page either shows the next item, "Inbox Zero", or redirects.
    /// </summary>
    public async Task ClickConfirmAsync()
    {
        var currentUrl = _page.Url;
        await ConfirmButton.ClickWhenEnabledAsync();

        // Wait for processing to complete - either URL changes or InboxZero appears
        await _page.WaitForFunctionAsync(
            @"(currentUrl) => {
                // Check if URL changed (redirected to next item or different page)
                if (window.location.href !== currentUrl) return true;
                // Check if Inbox Zero message appeared
                if (document.body.textContent.includes('Inbox Zero')) return true;
                return false;
            }",
            currentUrl,
            new() { Timeout = 10000 }
        );
    }

    /// <summary>
    /// Sets the desired outcome field for a project.
    /// </summary>
    public async Task SetDesiredOutcomeAsync(string outcome)
    {
        await DesiredOutcomeInput.FillAsync(outcome);
    }

    /// <summary>
    /// Sets the initial action field for a project.
    /// </summary>
    public async Task SetInitialActionAsync(string action)
    {
        await InitialActionInput.FillAsync(action);
    }
}
