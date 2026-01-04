using Microsoft.Playwright;

namespace GTDApp.E2E.Pages;

/// <summary>
/// Page helper for /projects - keeps selectors in one place.
/// </summary>
public class ProjectsPage
{
    private readonly IPage _page;
    private readonly string _baseUrl;

    public ProjectsPage(IPage page, string baseUrl)
    {
        _page = page;
        _baseUrl = baseUrl;
    }

    // Page header
    public ILocator Header => _page.Locator(".ir-page-title:has-text('Projects')");
    public ILocator Subtitle => _page.Locator(".ir-page-subtitle");

    // Buttons
    public ILocator NewProjectButton => _page.Locator("button:has-text('New Project')");
    public ILocator CreateFirstProjectButton => _page.Locator("button:has-text('Create First Project')");

    // Tabs
    public ILocator ActiveTab => _page.Locator(".ir-tab:has-text('Active')");
    public ILocator OnHoldTab => _page.Locator(".ir-tab:has-text('On Hold')");
    public ILocator CompletedTab => _page.Locator(".ir-tab:has-text('Completed')");
    public ILocator AllTab => _page.Locator(".ir-tab:has-text('All')");

    // Project cards
    public ILocator ProjectCard(string titleFragment) =>
        _page.Locator($".ir-card:has-text('{titleFragment}')");

    public ILocator AllProjectCards => _page.Locator(".ir-card");

    // Complete button on card
    public ILocator CompleteButton(string titleFragment) =>
        ProjectCard(titleFragment).Locator(".ir-complete");

    // Empty state
    public ILocator EmptyState => _page.Locator(".ir-empty");

    // Create modal
    public ILocator CreateModal => _page.Locator(".ir-modal:has-text('Create New Project')");
    public ILocator TitleInput => _page.Locator(".ir-modal input[placeholder*='project']");
    public ILocator DescriptionTextarea => _page.Locator(".ir-modal textarea").First;
    public ILocator DesiredOutcomeTextarea => _page.Locator(".ir-modal textarea").Nth(1);
    public ILocator FirstNextActionInput => _page.Locator(".ir-modal input[placeholder='Optional']");
    public ILocator CreateProjectButton => _page.Locator(".ir-modal button:has-text('Create Project')");
    public ILocator CancelButton => _page.Locator(".ir-modal button:has-text('Cancel')");

    // Navigation
    public async Task NavigateAsync()
    {
        await BlazorPageHelper.NavigateAndWaitForBlazorAsync(_page, $"{_baseUrl}/projects", Header);
    }

    // Actions
    public async Task ClickNewProjectAsync()
    {
        await NewProjectButton.ClickAsync();
        await CreateModal.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 5000 });
    }

    public async Task CreateProjectAsync(string title, string? description = null, string? desiredOutcome = null, string? firstAction = null)
    {
        await ClickNewProjectAsync();
        await TypeInModalInputAsync(TitleInput, title);

        if (!string.IsNullOrEmpty(description))
        {
            await DescriptionTextarea.FillAsync(description);
        }

        if (!string.IsNullOrEmpty(desiredOutcome))
        {
            await DesiredOutcomeTextarea.FillAsync(desiredOutcome);
        }

        if (!string.IsNullOrEmpty(firstAction))
        {
            await FirstNextActionInput.FillAsync(firstAction);
        }

        await CreateProjectButton.ClickWhenEnabledAsync();
        await CreateModal.WaitForAsync(new() { State = WaitForSelectorState.Hidden, Timeout = 5000 });
    }

    private async Task TypeInModalInputAsync(ILocator input, string text)
    {
        await input.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 5000 });
        await input.ClickAsync();
        await _page.EvaluateAsync(@"
            (text) => {
                const input = document.querySelector('.ir-modal input[placeholder*=""project""]');
                if (!input) throw new Error('Input not found');
                input.value = text;
                input.dispatchEvent(new InputEvent('input', { bubbles: true, data: text }));
                input.dispatchEvent(new Event('change', { bubbles: true }));
            }
        ", text);
        // Wait for Create button to be visible (form processed)
        await CreateProjectButton.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 5000 });
    }

    public async Task ClickProjectAsync(string titleFragment)
    {
        await ProjectCard(titleFragment).ClickAsync();
    }

    public async Task CompleteProjectAsync(string titleFragment)
    {
        var card = ProjectCard(titleFragment);
        await CompleteButton(titleFragment).ClickAsync();
        // Wait for card to disappear (moved to completed tab)
        await card.WaitForAsync(new() { State = WaitForSelectorState.Hidden, Timeout = 5000 });
    }

    public async Task SelectTabAsync(string tabName)
    {
        var tab = tabName.ToLower() switch
        {
            "active" => ActiveTab,
            "on hold" => OnHoldTab,
            "completed" => CompletedTab,
            "all" => AllTab,
            _ => throw new ArgumentException($"Unknown tab: {tabName}")
        };
        await tab.ClickAsync();
        await _page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
    }
}
