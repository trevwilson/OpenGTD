using GTDApp.Application.DTOs;

namespace GTDApp.Application.Interfaces;

public interface IInboxService
{
    Task<List<InboxItemDto>> GetUnprocessedItemsAsync();
    Task<InboxItemDto?> GetNextUnprocessedItemAsync();
    Task<InboxItemDto?> GetByIdAsync(int id);
    Task<InboxItemDto> CreateAsync(string title, string? description = null);
    Task DeleteAsync(int id);
    Task<int> GetUnprocessedCountAsync();
}
