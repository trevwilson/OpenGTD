using OpenGTD.Shared.Exceptions;
using OpenGTD.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace OpenGTD.Features.Contexts;

public class ContextService : IContextService
{
    private readonly GTDDbContext _context;
    private readonly ILogger<ContextService> _logger;

    public ContextService(GTDDbContext context, ILogger<ContextService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<Context>> GetActiveContextsAsync()
    {
        return await _context.Contexts
            .Where(c => c.IsActive)
            .OrderBy(c => c.SortOrder)
            .Select(c => new Context
            {
                Id = c.Id,
                Name = c.Name,
                DisplayName = c.DisplayName,
                Description = c.Description,
                Icon = c.Icon,
                IsActive = c.IsActive,
                SortOrder = c.SortOrder,
                CreatedAt = c.CreatedAt,
                ModifiedAt = c.ModifiedAt,
                ActiveActionCount = _context.ActionItems.Count(a => a.ContextId == c.Id && a.Status == Actions.ActionItemStatus.Active)
            })
            .ToListAsync();
    }

    public async Task<List<Context>> GetAllAsync()
    {
        return await _context.Contexts
            .OrderBy(c => c.SortOrder)
            .Select(c => new Context
            {
                Id = c.Id,
                Name = c.Name,
                DisplayName = c.DisplayName,
                Description = c.Description,
                Icon = c.Icon,
                IsActive = c.IsActive,
                SortOrder = c.SortOrder,
                CreatedAt = c.CreatedAt,
                ModifiedAt = c.ModifiedAt,
                ActiveActionCount = _context.ActionItems.Count(a => a.ContextId == c.Id && a.Status == Actions.ActionItemStatus.Active)
            })
            .ToListAsync();
    }

    public async Task<Context?> GetByIdAsync(Guid id)
    {
        var contextEntity = await _context.Contexts.FindAsync(id);
        if (contextEntity == null)
        {
            return null;
        }

        contextEntity.ActiveActionCount = await _context.ActionItems
            .CountAsync(a => a.ContextId == id && a.Status == Actions.ActionItemStatus.Active);

        return contextEntity;
    }

    public async Task<Context> CreateAsync(Context input)
    {
        // Auto-generate DisplayName if not provided
        var displayName = input.DisplayName;
        if (string.IsNullOrWhiteSpace(displayName))
        {
            displayName = input.Name.StartsWith('@') ? input.Name : $"@{input.Name}";
        }

        // Auto-calculate SortOrder if not provided
        int sortOrder;
        if (input.SortOrder.HasValue)
        {
            sortOrder = input.SortOrder.Value;
        }
        else
        {
            var maxSortOrder = await _context.Contexts
                .Select(c => c.SortOrder)
                .MaxAsync();
            sortOrder = (maxSortOrder ?? 0) + 1;
        }

        var contextEntity = new Context
        {
            Name = input.Name,
            DisplayName = displayName,
            Description = input.Description,
            Icon = input.Icon,
            IsActive = input.IsActive,
            SortOrder = sortOrder
        };

        _context.Contexts.Add(contextEntity);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Created context with ID {ContextId} and name {Name}", contextEntity.Id, contextEntity.Name);

        // New contexts have no actions yet
        contextEntity.ActiveActionCount = 0;
        return contextEntity;
    }

    public async Task<Context> UpdateAsync(Guid id, Context input)
    {
        var contextEntity = await _context.Contexts.FindAsync(id);
        if (contextEntity == null)
        {
            throw new EntityNotFoundException("Context", id);
        }

        // Auto-generate DisplayName if not provided
        var displayName = input.DisplayName;
        if (string.IsNullOrWhiteSpace(displayName))
        {
            displayName = input.Name.StartsWith('@') ? input.Name : $"@{input.Name}";
        }

        contextEntity.Name = input.Name;
        contextEntity.DisplayName = displayName;
        contextEntity.Description = input.Description;
        contextEntity.Icon = input.Icon;
        contextEntity.IsActive = input.IsActive;
        if (input.SortOrder.HasValue)
        {
            contextEntity.SortOrder = input.SortOrder.Value;
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("Updated context with ID {ContextId}", id);

        contextEntity.ActiveActionCount = await _context.ActionItems
            .CountAsync(a => a.ContextId == id && a.Status == Actions.ActionItemStatus.Active);

        return contextEntity;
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
