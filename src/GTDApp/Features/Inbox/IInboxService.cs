namespace GTDApp.Features.Inbox;

public interface IInboxService
{
    /// <summary>
    /// Event fired when inbox state changes (item created, deleted, or processed).
    /// Subscribers should use InvokeAsync(StateHasChanged) for Blazor components.
    /// </summary>
    event Func<Task>? OnChange;

    Task<List<InboxItemDto>> GetUnprocessedItemsAsync();
    Task<InboxItemDto?> GetNextUnprocessedItemAsync();
    Task<InboxItemDto?> GetByIdAsync(Guid id);
    Task<InboxItemDto> CreateAsync(string title, string? description = null);
    Task<InboxItemDto> CreateAsync(CreateInboxItemDto dto);
    Task DeleteAsync(Guid id);
    Task<int> GetUnprocessedCountAsync();

    /// <summary>
    /// Notifies subscribers that inbox data has changed externally (e.g., via database seeding).
    /// </summary>
    Task NotifyChangeAsync();
}
