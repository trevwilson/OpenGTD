using Microsoft.Playwright;

namespace OpenGTD.E2E.Pages;

/// <summary>
/// Page helper for /someday-maybe - keeps selectors in one place.
/// </summary>
public class SomedayMaybePage
{
    private readonly IPage _page;
    private readonly string _baseUrl;

    public SomedayMaybePage(IPage page, string baseUrl)
    {
        _page = page;
        _baseUrl = baseUrl;
    }

    // Page header
    public ILocator Header => _page.Locator(".ir-page-title:has-text('Someday/Maybe')");
    public ILocator Subtitle => _page.Locator(".ir-page-subtitle");

    // Buttons
    public ILocator NewItemButton => _page.Locator("button:has-text('New Item')");

    // Tabs
    public ILocator AllTab => _page.Locator(".ir-tab:has-text('All')");
    public ILocator DueForReviewTab => _page.Locator(".ir-tab:has-text('Due for Review')");

    // Item cards
    public ILocator ItemCard(string titleFragment) =>
        _page.Locator($".ir-card:has-text('{titleFragment}')");

    public ILocator AllItemCards => _page.Locator(".ir-card");

    // Card actions - icon buttons with title attributes
    public ILocator ConvertToActionButton(string titleFragment) =>
        ItemCard(titleFragment).Locator("button[title='Convert to Action']");

    public ILocator DeleteButton(string titleFragment) =>
        ItemCard(titleFragment).Locator("button[title='Delete']");

    // Empty state
    public ILocator EmptyState => _page.Locator(".ir-empty");

    // Create modal
    public ILocator CreateModal => _page.Locator(".ir-modal:has-text('Someday/Maybe Item')");
    public ILocator TitleInput => _page.Locator(".ir-modal input[placeholder*='idea']");
    public ILocator DescriptionTextarea => _page.Locator(".ir-modal textarea");
    public ILocator CategoryInput => _page.Locator(".ir-modal input[placeholder*='Travel']");
    public ILocator ReviewDateInput => _page.Locator(".ir-modal input[type='date']");
    public ILocator CreateItemButton => _page.Locator(".ir-modal button:has-text('Create Item')");
    public ILocator CancelButton => _page.Locator(".ir-modal button:has-text('Cancel')");

    // Convert to Action modal
    public ILocator ConvertModal => _page.Locator(".ir-modal:has-text('Convert to Action')");
    public ILocator ConvertButton => _page.Locator(".ir-modal button:has-text('Convert to Action')");

    // Edit modal (same as create modal but with different title)
    public ILocator EditModal => _page.Locator(".ir-modal:has-text('Edit Someday/Maybe Item')");

    // Delete confirmation modal
    public ILocator DeleteModal => _page.Locator(".ir-modal:has-text('Delete Someday/Maybe Item')");
    public ILocator ConfirmDeleteButton => DeleteModal.Locator("button:has-text('Delete')");

    // Navigation
    public async Task NavigateAsync()
    {
        await ReactPageHelper.NavigateAndWaitAsync(_page, $"{_baseUrl}/#/someday-maybe", Header);
    }

    // Actions
    public async Task ClickNewItemAsync()
    {
        await NewItemButton.ClickAsync();
        // Wait for modal to appear
        await TitleInput.WaitForAsync(new() { Timeout = 5000 });
    }

    public async Task CreateItemAsync(string title, string? description = null, string? category = null)
    {
        await ClickNewItemAsync();
        // React inputs work with native Playwright fill
        await TitleInput.FillAsync(title);

        if (!string.IsNullOrEmpty(description))
        {
            await DescriptionTextarea.FillAsync(description);
        }

        if (!string.IsNullOrEmpty(category))
        {
            await CategoryInput.FillAsync(category);
        }

        await CreateItemButton.ClickAsync();
        // Wait for modal to close - indicates the async create completed
        await CreateModal.WaitForAsync(new() { State = WaitForSelectorState.Hidden });
    }

    public async Task ClickItemAsync(string titleFragment)
    {
        await ItemCard(titleFragment).ClickAsync();
    }

    public async Task ConvertToActionAsync(string titleFragment)
    {
        await ConvertToActionButton(titleFragment).ClickAsync();
        await ConvertButton.ClickAsync();
        // Wait for modal to close - indicates the async conversion completed
        await ConvertModal.WaitForAsync(new() { State = WaitForSelectorState.Hidden });
    }

    public async Task DeleteItemAsync(string titleFragment)
    {
        await DeleteButton(titleFragment).ClickAsync();
        await ConfirmDeleteButton.ClickAsync();
        // Wait for modal to close - indicates the async delete completed
        await DeleteModal.WaitForAsync(new() { State = WaitForSelectorState.Hidden });
    }

    public async Task SelectTabAsync(string tabName)
    {
        var tab = tabName.ToLower() switch
        {
            "all" => AllTab,
            "due for review" => DueForReviewTab,
            _ => throw new ArgumentException($"Unknown tab: {tabName}")
        };
        await tab.ClickAsync();
        await _page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
    }
}
