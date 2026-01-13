using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace OpenGTD.E2E.Pages;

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

    [GeneratedRegex(@"^Active\s*\d*$")]
    private static partial Regex ActiveTabRegex();

    [GeneratedRegex(@"^Inactive\s*\d*$")]
    private static partial Regex InactiveTabRegex();

    // Context cards
    public ILocator ContextCard(string titleFragment) =>
        _page.Locator($".ir-card:has-text('{titleFragment}')");

    public ILocator AllContextCards => _page.Locator(".ir-card");

    // Card actions - icon button with title attribute
    public ILocator DeleteButton(string titleFragment) =>
        ContextCard(titleFragment).Locator("button[title='Delete']");

    // Empty state
    public ILocator EmptyState => _page.Locator(".ir-empty");

    // Create/Edit modal
    public ILocator CreateModal => _page.Locator(".ir-modal:has-text('Create Context')");
    public ILocator EditModal => _page.Locator(".ir-modal:has-text('Edit Context')");
    public ILocator NameInput => _page.Locator(".ir-modal input[placeholder='e.g., phone']").First;
    public ILocator DisplayNameInput => _page.Locator(".ir-modal input[placeholder*='@']");
    public ILocator DescriptionTextarea => _page.Locator(".ir-modal textarea");
    public ILocator IconInput => _page.Locator(".ir-modal input[placeholder='e.g., phone']").Last;
    public ILocator ActiveCheckbox => _page.Locator(".ir-modal .ir-checkbox input[type='checkbox']");
    public ILocator CreateContextButton => _page.Locator(".ir-modal button:has-text('Create')");
    public ILocator SaveChangesButton => _page.Locator(".ir-modal button:has-text('Save')");
    public ILocator CancelButton => _page.Locator(".ir-modal button:has-text('Cancel')");

    // Delete confirmation modal
    public ILocator DeleteModal => _page.Locator(".ir-modal:has-text('Delete Context')");
    public ILocator ConfirmDeleteButton => DeleteModal.Locator("button:has-text('Delete')");

    // Navigation
    public async Task NavigateAsync()
    {
        await ReactPageHelper.NavigateAndWaitAsync(_page, $"{_baseUrl}/#/contexts", Header);
    }

    // Actions
    public async Task ClickNewContextAsync()
    {
        await NewContextButton.ClickAsync();
        // Wait for modal to appear
        await NameInput.WaitForAsync(new() { Timeout = 5000 });
    }

    public async Task CreateContextAsync(string name, string? displayName = null, string? description = null, string? icon = null)
    {
        await ClickNewContextAsync();
        // React inputs work with native Playwright fill
        await NameInput.FillAsync(name);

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

        await CreateContextButton.ClickAsync();
        // Callers assert the created item is visible, which implies modal closed
    }

    public async Task ClickContextAsync(string titleFragment)
    {
        await ContextCard(titleFragment).ClickAsync();
        // Test asserts EditModal is visible, which handles timing
    }

    public async Task DeleteContextAsync(string titleFragment)
    {
        await DeleteButton(titleFragment).ClickAsync();
        // ConfirmDeleteButton.ClickAsync() waits for button to be actionable
        await ConfirmDeleteButton.ClickAsync();
        // Callers assert the item is gone, which implies modal closed and delete completed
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
        await _page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
    }
}
