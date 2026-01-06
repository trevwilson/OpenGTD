using GTDApp.Features.Actions;
using GTDApp.Features.Inbox;
using GTDApp.Features.Projects;
using GTDApp.Shared.Persistence;
using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;

namespace GTDApp.Web.Components.Pages;

public partial class Home : ComponentBase, IDisposable
{
    private int _inboxCount;
    private int _nextActionsCount;
    private int _activeProjectsCount;

    [Inject]
    private IInboxService InboxService { get; set; } = default!;

    [Inject]
    private IDbContextFactory<GTDDbContext> DbContextFactory { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        InboxService.OnChange += OnInboxChangedAsync;
        await LoadCounts();
    }

    private async Task OnInboxChangedAsync()
    {
        _inboxCount = await InboxService.GetUnprocessedCountAsync();
        await InvokeAsync(StateHasChanged);
    }

    private async Task LoadCounts()
    {
        _inboxCount = await InboxService.GetUnprocessedCountAsync();

        using var context = DbContextFactory.CreateDbContext();

        _nextActionsCount = await context.ActionItems
            .CountAsync(a => a.Status == ActionItemStatus.Active && a.IsNextAction);

        _activeProjectsCount = await context.Projects
            .CountAsync(p => p.Status == ProjectStatus.Active);
    }

    public void Dispose()
    {
        InboxService.OnChange -= OnInboxChangedAsync;
        GC.SuppressFinalize(this);
    }
}
