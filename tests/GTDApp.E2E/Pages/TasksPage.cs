using Microsoft.Playwright;

namespace GTDApp.E2E.Pages;

/// <summary>
/// Page helper for /tasks - keeps selectors in one place.
/// </summary>
public class TasksPage
{
    private readonly IPage _page;
    private readonly string _baseUrl;

    public TasksPage(IPage page, string baseUrl)
    {
        _page = page;
        _baseUrl = baseUrl;
    }

    // Page header
    public ILocator Header => _page.Locator(".ir-page-title:has-text('All Tasks')");
    public ILocator Subtitle => _page.Locator(".ir-page-subtitle");

    // Buttons
    public ILocator NewTaskButton => _page.Locator("button:has-text('New Task')");

    // Status tabs
    public ILocator ActiveTab => _page.Locator(".ir-tab:has-text('Active')");
    public ILocator WaitingTab => _page.Locator(".ir-tab:has-text('Waiting')");
    public ILocator CompletedTab => _page.Locator(".ir-tab:has-text('Completed')");
    public ILocator AllTab => _page.Locator(".ir-tab:has-text('All')");

    // Task cards
    public ILocator TaskCard(string titleFragment) =>
        _page.Locator($".ir-card:has-text('{titleFragment}')");

    public ILocator AllTaskCards => _page.Locator(".ir-card");

    // Complete button on card
    public ILocator CompleteButton(string titleFragment) =>
        TaskCard(titleFragment).Locator(".ir-complete");

    // Badges on cards
    public ILocator NextBadge(string titleFragment) =>
        TaskCard(titleFragment).Locator(".ir-badge:has-text('Next')");

    // Empty state
    public ILocator EmptyState => _page.Locator(".ir-empty");

    // Filters
    public ILocator ContextFilter => _page.Locator(".ir-filter-group:has-text('Context') select");
    public ILocator PriorityFilter => _page.Locator(".ir-filter-group:has-text('Priority') select");
    public ILocator EnergyFilter => _page.Locator(".ir-filter-group:has-text('Energy') select");
    public ILocator SortFilter => _page.Locator(".ir-filter-group:has-text('Sort') select");
    public ILocator ClearFiltersButton => _page.Locator("button:has-text('Clear filters')");

    // Create modal
    public ILocator CreateModal => _page.Locator(".ir-modal:has-text('Create New Task')");
    public ILocator TitleInput => _page.Locator(".ir-modal input[placeholder*='needs to be done']");
    public ILocator DescriptionTextarea => _page.Locator(".ir-modal textarea");
    public ILocator CreateTaskButton => _page.Locator(".ir-modal button:has-text('Create Task')");
    public ILocator CancelButton => _page.Locator(".ir-modal button:has-text('Cancel')");

    // Edit modal
    public ILocator EditModal => _page.Locator(".ir-modal:has-text('Edit')");
    public ILocator SaveButton => _page.Locator(".ir-modal button:has-text('Save')");

    // Navigation
    public async Task NavigateAsync()
    {
        await _page.GotoAsync($"{_baseUrl}/tasks");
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
    public async Task ClickNewTaskAsync()
    {
        await NewTaskButton.ClickAsync();
        await _page.WaitForTimeoutAsync(300);
    }

    public async Task CreateTaskAsync(string title, string? description = null)
    {
        await ClickNewTaskAsync();
        await TypeInModalInputAsync(title);

        if (!string.IsNullOrEmpty(description))
        {
            await DescriptionTextarea.FillAsync(description);
        }

        await CreateTaskButton.ClickAsync();
        await _page.WaitForTimeoutAsync(500);
    }

    private async Task TypeInModalInputAsync(string text)
    {
        await TitleInput.ClickAsync();
        await _page.EvaluateAsync(@"
            (text) => {
                const input = document.querySelector('.ir-modal input[placeholder*=""needs to be done""]');
                if (!input) throw new Error('Input not found');
                input.value = text;
                input.dispatchEvent(new InputEvent('input', { bubbles: true, data: text }));
                input.dispatchEvent(new Event('change', { bubbles: true }));
            }
        ", text);
        await _page.WaitForTimeoutAsync(300);
    }

    public async Task ClickTaskAsync(string titleFragment)
    {
        await TaskCard(titleFragment).ClickAsync();
    }

    public async Task CompleteTaskAsync(string titleFragment)
    {
        await CompleteButton(titleFragment).ClickAsync();
        await _page.WaitForTimeoutAsync(500);
    }

    public async Task SelectStatusTabAsync(string tabName)
    {
        var tab = tabName.ToLower() switch
        {
            "active" => ActiveTab,
            "waiting" => WaitingTab,
            "completed" => CompletedTab,
            "all" => AllTab,
            _ => throw new ArgumentException($"Unknown tab: {tabName}")
        };
        await tab.ClickAsync();
        await _page.WaitForTimeoutAsync(300);
    }

    public async Task FilterByPriorityAsync(string priority)
    {
        await PriorityFilter.SelectOptionAsync(priority);
        await _page.WaitForTimeoutAsync(300);
    }

    public async Task ClearFiltersAsync()
    {
        await ClearFiltersButton.ClickAsync();
        await _page.WaitForTimeoutAsync(300);
    }
}
