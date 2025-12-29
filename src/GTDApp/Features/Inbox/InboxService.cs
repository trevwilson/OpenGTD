using GTDApp.Shared.Exceptions;
using GTDApp.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GTDApp.Features.Inbox;

public class InboxService : IInboxService
{
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly ILogger<InboxService> _logger;

    public event Func<Task>? OnChange;

    public InboxService(IDbContextFactory<GTDDbContext> contextFactory, ILogger<InboxService> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    private async Task NotifyChangeAsync()
    {
        if (OnChange != null)
        {
            await OnChange.Invoke();
        }
    }

    public async Task<List<InboxItemDto>> GetUnprocessedItemsAsync()
    {
        using var context = _contextFactory.CreateDbContext();
        // All items in inbox are unprocessed - processed items are deleted
        return await context.InboxItems
            .OrderBy(i => i.CapturedAt)
            .Select(i => MapToDto(i))
            .ToListAsync();
    }

    public async Task<InboxItemDto?> GetNextUnprocessedItemAsync()
    {
        using var context = _contextFactory.CreateDbContext();
        // All items in inbox are unprocessed - processed items are deleted
        var item = await context.InboxItems
            .OrderBy(i => i.CapturedAt)
            .FirstOrDefaultAsync();

        return item == null ? null : MapToDto(item);
    }

    public async Task<InboxItemDto?> GetByIdAsync(int id)
    {
        using var context = _contextFactory.CreateDbContext();
        var item = await context.InboxItems.FindAsync(id);
        return item == null ? null : MapToDto(item);
    }

    public async Task<InboxItemDto> CreateAsync(string title, string? description = null)
    {
        return await CreateAsync(new CreateInboxItemDto
        {
            Title = title,
            Description = description,
            Type = InboxItemType.Note
        });
    }

    public async Task<InboxItemDto> CreateAsync(CreateInboxItemDto dto)
    {
        _logger.LogInformation("Creating new inbox item with title: {Title}, type: {Type}", dto.Title, dto.Type);

        using var context = _contextFactory.CreateDbContext();
        var item = new InboxItem
        {
            Title = dto.Title,
            Description = dto.Description,
            Type = dto.Type,
            SourcePath = dto.SourcePath,
            ExternalId = dto.ExternalId,
            ExternalSource = dto.ExternalSource,
            CapturedAt = DateTime.UtcNow
        };

        context.InboxItems.Add(item);
        await context.SaveChangesAsync();

        _logger.LogInformation("Created inbox item with ID: {InboxItemId}", item.Id);

        await NotifyChangeAsync();

        return MapToDto(item);
    }

    public async Task DeleteAsync(int id)
    {
        _logger.LogInformation("Deleting inbox item with ID: {InboxItemId}", id);

        using var context = _contextFactory.CreateDbContext();
        var item = await context.InboxItems.FindAsync(id);
        if (item == null)
        {
            _logger.LogWarning("Attempted to delete non-existent inbox item with ID: {InboxItemId}", id);
            throw new EntityNotFoundException("InboxItem", id);
        }

        context.InboxItems.Remove(item);
        await context.SaveChangesAsync();
        _logger.LogInformation("Deleted inbox item with ID: {InboxItemId}", id);

        await NotifyChangeAsync();
    }

    public async Task<int> GetUnprocessedCountAsync()
    {
        using var context = _contextFactory.CreateDbContext();
        // All items in inbox are unprocessed - processed items are deleted
        return await context.InboxItems.CountAsync();
    }

    private static InboxItemDto MapToDto(InboxItem item) => new()
    {
        Id = item.Id,
        Title = item.Title,
        Description = item.Description,
        Type = item.Type.ToString(),
        CapturedAt = item.CapturedAt,
        SourcePath = item.SourcePath
    };
}
