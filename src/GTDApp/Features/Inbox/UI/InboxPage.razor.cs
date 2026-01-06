using GTDApp.Web.Components.IR;
using Microsoft.AspNetCore.Components;

namespace GTDApp.Features.Inbox.UI;

public partial class InboxPage : ComponentBase, IDisposable
{
    private List<InboxItemDto> _allItems = new();
    private List<InboxItemDto> _items = new();
    private string? _searchText;
    private bool _isLoading = true;

    [Inject]
    private IInboxService InboxService { get; set; } = default!;

    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        InboxService.OnChange += OnDataChangedAsync;
        await LoadItems();
    }

    private async Task OnDataChangedAsync()
    {
        await LoadItems();
        await InvokeAsync(StateHasChanged);
    }

    private async Task LoadItems()
    {
        _isLoading = true;
        try
        {
            _allItems = await InboxService.GetUnprocessedItemsAsync();
            ApplyFilters();
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void ApplyFilters()
    {
        if (string.IsNullOrWhiteSpace(_searchText))
        {
            _items = _allItems;
            return;
        }

        _items = _allItems.Where(i =>
            i.Title.Contains(_searchText, StringComparison.OrdinalIgnoreCase) ||
            (i.SourcePath != null && i.SourcePath.Contains(_searchText, StringComparison.OrdinalIgnoreCase)) ||
            i.Type.Contains(_searchText, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    private async Task DeleteItem(int id)
    {
        await InboxService.DeleteAsync(id);
        await LoadItems();
    }

    private void ProcessItem(int id)
    {
        NavigationManager.NavigateTo($"/process/{id}");
    }

    private static IrBadgeVariant GetBadgeVariant(string type) => type.ToLower() switch
    {
        "email" => IrBadgeVariant.Info,
        "filereference" => IrBadgeVariant.Neutral,
        "url" or "urlreference" => IrBadgeVariant.Success,
        _ => IrBadgeVariant.Neutral
    };

    private static string GetTypeLabel(string type) => type.ToLower() switch
    {
        "email" => "Email",
        "filereference" => "File",
        "url" or "urlreference" => "Link",
        "thought" => "Thought",
        _ => type
    };

    private static string FormatDate(DateTime date)
    {
        var local = date.ToLocalTime();
        var today = DateTime.Today;
        var yesterday = today.AddDays(-1);

        if (local.Date == today)
            return local.ToString("h:mm tt");
        if (local.Date == yesterday)
            return "Yesterday";
        if (local.Date > today.AddDays(-7))
            return local.ToString("ddd");
        return local.ToString("MMM d");
    }

    public void Dispose()
    {
        InboxService.OnChange -= OnDataChangedAsync;
        GC.SuppressFinalize(this);
    }
}
