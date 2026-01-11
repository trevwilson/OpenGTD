using GTDApp.Shared.Exceptions;
using GTDApp.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GTDApp.Features.Contexts;

public class ContextService : IContextService
{
    private readonly GTDDbContext _context;
    private readonly ILogger<ContextService> _logger;

    public ContextService(GTDDbContext context, ILogger<ContextService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<ContextDto>> GetActiveContextsAsync()
    {
        return await _context.Contexts
            .Where(c => c.IsActive)
            .OrderBy(c => c.SortOrder)
            .Select(c => new ContextDto
            {
                Id = c.Id,
                Name = c.Name,
                DisplayName = c.DisplayName,
                Description = c.Description,
                Icon = c.Icon,
                IsActive = c.IsActive,
                SortOrder = c.SortOrder,
                ActiveActionCount = _context.ActionItems.Count(a => a.ContextId == c.Id && a.Status == Actions.ActionItemStatus.Active)
            })
            .ToListAsync();
    }

    public async Task<List<ContextDto>> GetAllAsync()
    {
        return await _context.Contexts
            .OrderBy(c => c.SortOrder)
            .Select(c => new ContextDto
            {
                Id = c.Id,
                Name = c.Name,
                DisplayName = c.DisplayName,
                Description = c.Description,
                Icon = c.Icon,
                IsActive = c.IsActive,
                SortOrder = c.SortOrder,
                ActiveActionCount = _context.ActionItems.Count(a => a.ContextId == c.Id && a.Status == Actions.ActionItemStatus.Active)
            })
            .ToListAsync();
    }

    public async Task<ContextDto?> GetByIdAsync(Guid id)
    {
        var contextEntity = await _context.Contexts.FindAsync(id);
        if (contextEntity == null)
        {
            return null;
        }

        var actionCount = await _context.ActionItems
            .CountAsync(a => a.ContextId == id && a.Status == Actions.ActionItemStatus.Active);

        return new ContextDto
        {
            Id = contextEntity.Id,
            Name = contextEntity.Name,
            DisplayName = contextEntity.DisplayName,
            Description = contextEntity.Description,
            Icon = contextEntity.Icon,
            IsActive = contextEntity.IsActive,
            SortOrder = contextEntity.SortOrder,
            ActiveActionCount = actionCount
        };
    }

    public async Task<ContextDto> CreateAsync(CreateContextDto dto)
    {

        // Auto-generate DisplayName if not provided
        var displayName = dto.DisplayName;
        if (string.IsNullOrWhiteSpace(displayName))
        {
            displayName = dto.Name.StartsWith('@') ? dto.Name : $"@{dto.Name}";
        }

        // Auto-calculate SortOrder if not provided
        int sortOrder;
        if (dto.SortOrder.HasValue)
        {
            sortOrder = dto.SortOrder.Value;
        }
        else
        {
            var maxSortOrder = await _context.Contexts
                .Select(c => (int?)c.SortOrder)
                .MaxAsync();
            sortOrder = (maxSortOrder ?? 0) + 1;
        }

        var contextEntity = new Context
        {
            Name = dto.Name,
            DisplayName = displayName,
            Description = dto.Description,
            Icon = dto.Icon,
            IsActive = dto.IsActive,
            SortOrder = sortOrder
        };

        _context.Contexts.Add(contextEntity);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Created context with ID {ContextId} and name {Name}", contextEntity.Id, contextEntity.Name);

        
        return new ContextDto
        {
            Id = contextEntity.Id,
            Name = contextEntity.Name,
            DisplayName = contextEntity.DisplayName,
            Description = contextEntity.Description,
            Icon = contextEntity.Icon,
            IsActive = contextEntity.IsActive,
            SortOrder = contextEntity.SortOrder,
            ActiveActionCount = 0 // New contexts have no actions yet
        };
    }

    public async Task<ContextDto> UpdateAsync(Guid id, UpdateContextDto dto)
    {
        var contextEntity = await _context.Contexts.FindAsync(id);
        if (contextEntity == null)
        {
            throw new EntityNotFoundException("Context", id);
        }

        // Auto-generate DisplayName if not provided
        var displayName = dto.DisplayName;
        if (string.IsNullOrWhiteSpace(displayName))
        {
            displayName = dto.Name.StartsWith('@') ? dto.Name : $"@{dto.Name}";
        }

        contextEntity.Name = dto.Name;
        contextEntity.DisplayName = displayName;
        contextEntity.Description = dto.Description;
        contextEntity.Icon = dto.Icon;
        contextEntity.IsActive = dto.IsActive;
        if (dto.SortOrder.HasValue)
        {
            contextEntity.SortOrder = dto.SortOrder.Value;
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("Updated context with ID {ContextId}", id);

        var actionCount = await _context.ActionItems
            .CountAsync(a => a.ContextId == id && a.Status == Actions.ActionItemStatus.Active);

        return new ContextDto
        {
            Id = contextEntity.Id,
            Name = contextEntity.Name,
            DisplayName = contextEntity.DisplayName,
            Description = contextEntity.Description,
            Icon = contextEntity.Icon,
            IsActive = contextEntity.IsActive,
            SortOrder = contextEntity.SortOrder,
            ActiveActionCount = actionCount
        };
    }

    public async Task DeleteAsync(Guid id)
    {
        var contextEntity = await _context.Contexts.FindAsync(id);
        if (contextEntity == null)
        {
            throw new EntityNotFoundException("Context", id);
        }

        // Explicitly set ContextId to null on related action items
        // This is done explicitly rather than relying on database cascade behavior
        // to ensure it works correctly across all database providers (including in-memory for testing)
        var affectedActionItems = await _context.ActionItems
            .Where(a => a.ContextId == id)
            .ToListAsync();

        if (affectedActionItems.Count > 0)
        {
            _logger.LogWarning(
                "Deleting context {ContextId} ({Name}) which has {Count} associated action items. Their ContextId will be set to null.",
                id, contextEntity.Name, affectedActionItems.Count);

            foreach (var actionItem in affectedActionItems)
            {
                actionItem.ContextId = null;
            }
        }

        _context.Contexts.Remove(contextEntity);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Deleted context with ID {ContextId} and name {Name}", id, contextEntity.Name);

            }
}
