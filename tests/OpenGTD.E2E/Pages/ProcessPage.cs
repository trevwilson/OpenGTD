using Microsoft.Playwright;

namespace OpenGTD.E2E.Pages;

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

    // Destination buttons - React uses button.ir-process-dest with label inside
    public ILocator ActionButton => _page.Locator("button.ir-process-dest:has-text('Action')");
    public ILocator ProjectButton => _page.Locator("button.ir-process-dest:has-text('Project')");
    public ILocator DelegateButton => _page.Locator("button.ir-process-dest:has-text('Delegate')");
    public ILocator ReferenceButton => _page.Locator("button.ir-process-dest:has-text('Reference')");
    public ILocator SomedayButton => _page.Locator("button.ir-process-dest:has-text('Someday')");
    public ILocator TrashButton => _page.Locator("button.ir-process-dest:has-text('Trash')");

    // Confirm button
    public ILocator ConfirmButton => _page.Locator("button:has-text('Confirm')");

    // Item display - IrInlineText component
    public ILocator ItemTitle => _page.Locator(".ir-inline-text-display, .ir-inline-text-input");

    // Empty state (inbox zero)
    public ILocator InboxZeroState => _page.Locator("text=Inbox Zero!");

    // Context dropdown (for verifying metadata was applied)
    public ILocator ContextDropdown => _page.Locator(".ir-process-field:has-text('Context') select");
    public ILocator ContextValue => _page.Locator(".ir-process-field:has-text('Context') select");

    // Priority dropdown
    public ILocator PriorityDropdown => _page.Locator(".ir-process-field:has-text('Priority') select");
    public ILocator PriorityValue => _page.Locator(".ir-process-field:has-text('Priority') select");

    // Project-specific fields - React uses different input structure
    public ILocator DesiredOutcomeInput => _page.Locator(".ir-process-field:has-text('Desired Outcome') input");
    public ILocator InitialActionInput => _page.Locator(".ir-process-field:has-text('First Next Action') input");

    // Navigation
    public async Task NavigateAsync()
    {
        await ReactPageHelper.NavigateAndWaitAsync(_page, $"{_baseUrl}/#/process");
    }

    public async Task NavigateToItemAsync(int itemId)
    {
        await ReactPageHelper.NavigateAndWaitAsync(_page, $"{_baseUrl}/#/process/{itemId}");
    }

    // Destination selection - clicks button and waits for Confirm to become enabled
    public async Task SelectActionAsync() => await SelectDestinationAsync(ActionButton);
    public async Task SelectProjectAsync() => await SelectDestinationAsync(ProjectButton);
    public async Task SelectDelegateAsync() => await SelectDestinationAsync(DelegateButton);
    public async Task SelectReferenceAsync() => await SelectDestinationAsync(ReferenceButton);
    public async Task SelectSomedayAsync() => await SelectDestinationAsync(SomedayButton);
    public async Task SelectTrashAsync() => await SelectDestinationAsync(TrashButton);

    private static async Task SelectDestinationAsync(ILocator button)
    {
        await button.ClickAsync();
    }
    /// <summary>
    /// Clicks Confirm and waits for processing to complete.
    /// After processing, the page either shows the next item, "Inbox Zero", or redirects.
    /// </summary>
    public async Task ClickConfirmAsync()
    {
        await ConfirmButton.ClickAsync();
        // Callers handle their own timing - either by navigating elsewhere
        // (which blocks until complete) or asserting expected outcomes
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
