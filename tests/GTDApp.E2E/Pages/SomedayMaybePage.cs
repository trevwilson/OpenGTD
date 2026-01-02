using Microsoft.Playwright;

namespace GTDApp.E2E.Pages;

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

    // Card actions
    public ILocator ConvertToActionButton(string titleFragment) =>
        ItemCard(titleFragment).Locator("button[title='Convert to Action']");

    public ILocator DeleteButton(string titleFragment) =>
        ItemCard(titleFragment).Locator("button[title='Delete']");

    // Empty state
    public ILocator EmptyState => _page.Locator(".ir-empty");

    // Create modal
    public ILocator CreateModal => _page.Locator(".ir-modal:has-text('New Someday/Maybe Item')");
    public ILocator TitleInput => _page.Locator(".ir-modal input[placeholder*='someday']");
    public ILocator DescriptionTextarea => _page.Locator(".ir-modal textarea");
    public ILocator CategoryInput => _page.Locator(".ir-modal input[placeholder*='Travel']");
    public ILocator ReviewDateInput => _page.Locator(".ir-modal input[type='date']");
    public ILocator CreateItemButton => _page.Locator(".ir-modal button:has-text('Create Item')");
    public ILocator CancelButton => _page.Locator(".ir-modal button:has-text('Cancel')");

    // Convert to Action modal
    public ILocator ConvertModal => _page.Locator(".ir-modal:has-text('Convert to Action')");
    public ILocator ConvertButton => _page.Locator(".ir-modal button:has-text('Convert to Action')");

    // Delete confirmation modal
    public ILocator DeleteModal => _page.Locator(".ir-modal:has-text('Delete Someday/Maybe Item')");
    public ILocator ConfirmDeleteButton => DeleteModal.Locator("button:has-text('Delete')");

    // Navigation
    public async Task NavigateAsync()
    {
        await _page.GotoAsync($"{_baseUrl}/someday-maybe");
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await WaitForBlazorCircuitAsync();
    }

    private async Task WaitForBlazorCircuitAsync()
    {
        const int maxAttempts = 50;
        for (int i = 0; i < maxAttempts; i++)
        {
            var status = await _page.EvaluateAsync<string>(@"
                () => {
                    if (typeof Blazor === 'undefined') return 'no-blazor';
                    if (!Blazor._internal?.navigationManager) return 'connecting';
                    return 'connected';
                }
            ");

            if (status == "connected") return;
            await _page.WaitForTimeoutAsync(100);
        }
    }

    // Actions
    public async Task ClickNewItemAsync()
    {
        await NewItemButton.ClickAsync();
        await _page.WaitForTimeoutAsync(300);
    }

    public async Task CreateItemAsync(string title, string? description = null, string? category = null)
    {
        await ClickNewItemAsync();
        await TypeInModalInputAsync(title);

        if (!string.IsNullOrEmpty(description))
        {
            await DescriptionTextarea.FillAsync(description);
        }

        if (!string.IsNullOrEmpty(category))
        {
            await CategoryInput.FillAsync(category);
        }

        await CreateItemButton.ClickAsync();
        await _page.WaitForTimeoutAsync(500);
    }

    private async Task TypeInModalInputAsync(string text)
    {
        await TitleInput.ClickAsync();
        await _page.EvaluateAsync(@"
            (text) => {
                const input = document.querySelector('.ir-modal input[placeholder*=""someday""]');
                if (!input) throw new Error('Input not found');
                input.value = text;
                input.dispatchEvent(new InputEvent('input', { bubbles: true, data: text }));
                input.dispatchEvent(new Event('change', { bubbles: true }));
            }
        ", text);
        await _page.WaitForTimeoutAsync(300);
    }

    public async Task ClickItemAsync(string titleFragment)
    {
        await ItemCard(titleFragment).ClickAsync();
    }

    public async Task ConvertToActionAsync(string titleFragment)
    {
        await ConvertToActionButton(titleFragment).ClickAsync();
        await _page.WaitForTimeoutAsync(300);
        // Click the convert button in the modal
        await ConvertButton.ClickAsync();
        await _page.WaitForTimeoutAsync(500);
    }

    public async Task DeleteItemAsync(string titleFragment)
    {
        await DeleteButton(titleFragment).ClickAsync();
        await _page.WaitForTimeoutAsync(300);
        // Click confirm in the delete modal
        await ConfirmDeleteButton.ClickAsync();
        await _page.WaitForTimeoutAsync(500);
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
        await _page.WaitForTimeoutAsync(300);
    }
}
