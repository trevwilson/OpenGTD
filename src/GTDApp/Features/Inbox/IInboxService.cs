namespace GTDApp.Features.Inbox;

public interface IInboxService
{
    Task<List<InboxItemDto>> GetUnprocessedItemsAsync();
    Task<InboxItemDto?> GetNextUnprocessedItemAsync();
    Task<InboxItemDto?> GetByIdAsync(int id);
    Task<InboxItemDto> CreateAsync(string title, string? description = null);
    Task<InboxItemDto> CreateAsync(CreateInboxItemDto dto);
    Task DeleteAsync(int id);
    Task<int> GetUnprocessedCountAsync();
}
