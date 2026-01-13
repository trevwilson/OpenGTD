using Microsoft.Playwright;

namespace OpenGTD.E2E.Pages;

/// <summary>
/// Page helper for /next-actions - keeps selectors in one place.
/// </summary>
public class NextActionsPage
{
    private readonly IPage _page;
    private readonly string _baseUrl;

    public NextActionsPage(IPage page, string baseUrl)
    {
        _page = page;
        _baseUrl = baseUrl;
    }

    // Action cards
    public ILocator ActionCard(string titleFragment) =>
        _page.Locator($".ir-card:has-text('{titleFragment}')");

    public ILocator AllActionCards => _page.Locator(".ir-card");

    // Empty state
    public ILocator EmptyState => _page.Locator("text=No actions");

    // Item count in header
    public ILocator ItemCount => _page.Locator(".ir-page-subtitle");

    // Badges/tags on cards (for verifying context, priority)
    public ILocator CardContext(string titleFragment) =>
        ActionCard(titleFragment).Locator(".ir-badge, .ir-tag");

    public ILocator CardPriorityBadge(string titleFragment) =>
        ActionCard(titleFragment).Locator(".ir-badge:has-text('High'), .ir-badge:has-text('Low')");

    // Page header
    public ILocator Header => _page.Locator(".ir-page-title:has-text('Next Actions')");

    // Navigation
    public async Task NavigateAsync()
    {
        await ReactPageHelper.NavigateAndWaitAsync(_page, $"{_baseUrl}/#/next-actions", Header);
    }
}
