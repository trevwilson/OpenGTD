using Microsoft.Playwright;

namespace GTDApp.E2E.Pages;

/// <summary>
/// Page helper for /contexts - keeps selectors in one place.
/// </summary>
public partial class ContextsPage
{
    private readonly IPage _page;
    private readonly string _baseUrl;

    public ContextsPage(IPage page, string baseUrl)
    {
        _page = page;
        _baseUrl = baseUrl;
    }

    // Page header
    public ILocator Header => _page.Locator(".ir-page-title:has-text('Contexts')");
    public ILocator Subtitle => _page.Locator(".ir-page-subtitle");

    // Buttons
    public ILocator NewContextButton => _page.Locator("button:has-text('New Context')");
    public ILocator CreateFirstContextButton => _page.Locator("button:has-text('Create First Context')");

    // Tabs - use exact text match to avoid 'Active' matching 'Inactive'
    public ILocator AllTab => _page.Locator(".ir-tab", new() { HasTextString = "All" }).First;
    public ILocator ActiveTab => _page.GetByRole(AriaRole.Tab, new() { NameRegex = ActiveTabRegex() });
    public ILocator InactiveTab => _page.GetByRole(AriaRole.Tab, new() { NameRegex = InactiveTabRegex() });

    [System.Text.RegularExpressions.GeneratedRegex("^Active")]
    private static partial System.Text.RegularExpressions.Regex ActiveTabRegex();

    [System.Text.RegularExpressions.GeneratedRegex("^Inactive")]
    private static partial System.Text.RegularExpressions.Regex InactiveTabRegex();

    // Context cards
    public ILocator ContextCard(string titleFragment) =>
        _page.Locator($".ir-card:has-text('{titleFragment}')");

    public ILocator AllContextCards => _page.Locator(".ir-card");

    // Card actions
    public ILocator DeleteButton(string titleFragment) =>
        ContextCard(titleFragment).Locator("button[title='Delete']");

    // Empty state
    public ILocator EmptyState => _page.Locator(".ir-empty");

    // Create/Edit modal
    public ILocator CreateModal => _page.Locator(".ir-modal:has-text('Create New Context')");
    public ILocator EditModal => _page.Locator(".ir-modal:has-text('Edit Context')");
    public ILocator NameInput => _page.Locator(".ir-modal input[placeholder='e.g., computer']");
    public ILocator DisplayNameInput => _page.Locator(".ir-modal input[placeholder*='@computer']");
    public ILocator DescriptionTextarea => _page.Locator(".ir-modal textarea");
    public ILocator IconInput => _page.Locator(".ir-modal input[placeholder*='emoji']");
    public ILocator ActiveCheckbox => _page.Locator(".ir-modal .ir-checkbox input[type='checkbox']");
    public ILocator CreateContextButton => _page.Locator(".ir-modal button:has-text('Create Context')");
    public ILocator SaveChangesButton => _page.Locator(".ir-modal button:has-text('Save Changes')");
    public ILocator CancelButton => _page.Locator(".ir-modal button:has-text('Cancel')");

    // Delete confirmation modal
    public ILocator DeleteModal => _page.Locator(".ir-modal:has-text('Delete Context')");
    public ILocator ConfirmDeleteButton => DeleteModal.Locator("button:has-text('Delete')");

    // Navigation
    public async Task NavigateAsync()
    {
        await BlazorPageHelper.NavigateAndWaitForBlazorAsync(_page, $"{_baseUrl}/contexts", Header);
    }

    // Actions
    public async Task ClickNewContextAsync()
    {
        await NewContextButton.ClickAsync();
        // Wait for modal to appear
        await CreateModal.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 5000 });
    }

    public async Task CreateContextAsync(string name, string? displayName = null, string? description = null, string? icon = null)
    {
        await ClickNewContextAsync();
        await TypeInModalInputAsync(name);

        if (!string.IsNullOrEmpty(displayName))
        {
            await DisplayNameInput.FillAsync(displayName);
        }

        if (!string.IsNullOrEmpty(description))
        {
            await DescriptionTextarea.FillAsync(description);
        }

        if (!string.IsNullOrEmpty(icon))
        {
            await IconInput.FillAsync(icon);
        }

        await CreateContextButton.ClickWhenEnabledAsync();
        // Wait for modal to close
        await CreateModal.WaitForAsync(new() { State = WaitForSelectorState.Hidden, Timeout = 5000 });
    }

    private async Task TypeInModalInputAsync(string text)
    {
        await NameInput.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 5000 });
        await NameInput.ClickAsync();
        await _page.EvaluateAsync(@"
            (text) => {
                const input = document.querySelector('.ir-modal input[placeholder=""e.g., computer""]');
                if (!input) throw new Error('Input not found');
                input.value = text;
                input.dispatchEvent(new InputEvent('input', { bubbles: true, data: text }));
                input.dispatchEvent(new Event('change', { bubbles: true }));
            }
        ", text);
        // Wait for Create button to become enabled (form is valid)
        await CreateContextButton.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 5000 });
    }

    public async Task ClickContextAsync(string titleFragment)
    {
        await ContextCard(titleFragment).ClickAsync();
        // Wait for edit modal to appear
        await EditModal.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 5000 });
    }

    public async Task DeleteContextAsync(string titleFragment)
    {
        await DeleteButton(titleFragment).ClickAsync();
        // Wait for delete confirmation modal
        await DeleteModal.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 5000 });
        await ConfirmDeleteButton.ClickWhenEnabledAsync();
        // Wait for modal to close and card to disappear
        await DeleteModal.WaitForAsync(new() { State = WaitForSelectorState.Hidden, Timeout = 5000 });
    }

    public async Task SelectTabAsync(string tabName)
    {
        var tab = tabName.ToLower() switch
        {
            "all" => AllTab,
            "active" => ActiveTab,
            "inactive" => InactiveTab,
            _ => throw new ArgumentException($"Unknown tab: {tabName}")
        };
        await tab.ClickAsync();
        // Let test assertions (which auto-wait) handle verifying content changed
        await _page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
    }
}
