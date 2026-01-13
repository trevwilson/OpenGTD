namespace OpenGTD.Features.Inbox;

public interface IInboxService
{
    Task<List<InboxItem>> GetUnprocessedItemsAsync();
    Task<InboxItem?> GetNextUnprocessedItemAsync();
    Task<InboxItem?> GetByIdAsync(Guid id);
    Task<InboxItem> CreateAsync(string title, string? description = null);
    Task<InboxItem> CreateAsync(InboxItem input);
    Task DeleteAsync(Guid id);
    Task<int> GetUnprocessedCountAsync();
}
