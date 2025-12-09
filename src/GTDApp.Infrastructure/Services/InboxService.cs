using GTDApp.Application.DTOs;
using GTDApp.Application.Interfaces;
using GTDApp.Domain.Entities;
using GTDApp.Domain.Enums;
using GTDApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GTDApp.Infrastructure.Services;

public class InboxService : IInboxService
{
    private readonly GTDDbContext _context;
    private readonly ILogger<InboxService> _logger;

    public InboxService(GTDDbContext context, ILogger<InboxService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<InboxItemDto>> GetUnprocessedItemsAsync()
    {
        return await _context.InboxItems
            .Where(i => !i.IsProcessed)
            .OrderBy(i => i.CapturedAt)
            .Select(i => MapToDto(i))
            .ToListAsync();
    }

    public async Task<InboxItemDto?> GetNextUnprocessedItemAsync()
    {
        var item = await _context.InboxItems
            .Where(i => !i.IsProcessed)
            .OrderBy(i => i.CapturedAt)
            .FirstOrDefaultAsync();

        return item == null ? null : MapToDto(item);
    }

    public async Task<InboxItemDto?> GetByIdAsync(int id)
    {
        var item = await _context.InboxItems.FindAsync(id);
        return item == null ? null : MapToDto(item);
    }

    public async Task<InboxItemDto> CreateAsync(string title, string? description = null)
    {
        _logger.LogInformation("Creating new inbox item with title: {Title}", title);

        var item = new InboxItem
        {
            Title = title,
            Description = description,
            Type = InboxItemType.Note,
            CapturedAt = DateTime.UtcNow,
            IsProcessed = false
        };

        _context.InboxItems.Add(item);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Created inbox item with ID: {InboxItemId}", item.Id);

        return MapToDto(item);
    }

    public async Task DeleteAsync(int id)
    {
        _logger.LogInformation("Deleting inbox item with ID: {InboxItemId}", id);

        var item = await _context.InboxItems.FindAsync(id);
        if (item != null)
        {
            _context.InboxItems.Remove(item);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Deleted inbox item with ID: {InboxItemId}", id);
        }
        else
        {
            _logger.LogWarning("Attempted to delete non-existent inbox item with ID: {InboxItemId}", id);
        }
    }

    public async Task<int> GetUnprocessedCountAsync()
    {
        return await _context.InboxItems.CountAsync(i => !i.IsProcessed);
    }

    private static InboxItemDto MapToDto(InboxItem item) => new()
    {
        Id = item.Id,
        Title = item.Title,
        Description = item.Description,
        Type = item.Type.ToString(),
        CapturedAt = item.CapturedAt,
        SourcePath = item.SourcePath,
        IsProcessed = item.IsProcessed
    };
}
