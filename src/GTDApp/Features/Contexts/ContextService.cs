using GTDApp.Shared.Exceptions;
using GTDApp.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GTDApp.Features.Contexts;

public class ContextService : IContextService
{
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly ILogger<ContextService> _logger;

    public event Func<Task>? OnChange;

    public ContextService(IDbContextFactory<GTDDbContext> contextFactory, ILogger<ContextService> logger)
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

    public async Task<List<ContextDto>> GetActiveContextsAsync()
    {
        using var context = _contextFactory.CreateDbContext();
        return await context.Contexts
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
                SortOrder = c.SortOrder
            })
            .ToListAsync();
    }

    public async Task<List<ContextDto>> GetAllAsync()
    {
        using var context = _contextFactory.CreateDbContext();
        return await context.Contexts
            .OrderBy(c => c.SortOrder)
            .Select(c => new ContextDto
            {
                Id = c.Id,
                Name = c.Name,
                DisplayName = c.DisplayName,
                Description = c.Description,
                Icon = c.Icon,
                IsActive = c.IsActive,
                SortOrder = c.SortOrder
            })
            .ToListAsync();
    }

    public async Task<ContextDto?> GetByIdAsync(int id)
    {
        using var context = _contextFactory.CreateDbContext();
        var contextEntity = await context.Contexts.FindAsync(id);
        if (contextEntity == null)
        {
            return null;
        }

        return new ContextDto
        {
            Id = contextEntity.Id,
            Name = contextEntity.Name,
            DisplayName = contextEntity.DisplayName,
            Description = contextEntity.Description,
            Icon = contextEntity.Icon,
            IsActive = contextEntity.IsActive,
            SortOrder = contextEntity.SortOrder
        };
    }

    public async Task<ContextDto> CreateAsync(CreateContextDto dto)
    {
        using var context = _contextFactory.CreateDbContext();

        // Validate Name is unique (case-insensitive)
        var nameExists = await context.Contexts
            .AnyAsync(c => c.Name.ToLower() == dto.Name.ToLower());
        if (nameExists)
        {
            throw new InvalidOperationException($"A context with the name '{dto.Name}' already exists.");
        }

        // Auto-generate DisplayName if not provided
        var displayName = dto.DisplayName;
        if (string.IsNullOrWhiteSpace(displayName))
        {
            displayName = dto.Name.StartsWith("@") ? dto.Name : $"@{dto.Name}";
        }

        // Auto-calculate SortOrder if not provided
        int sortOrder;
        if (dto.SortOrder.HasValue)
        {
            sortOrder = dto.SortOrder.Value;
        }
        else
        {
            var maxSortOrder = await context.Contexts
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

        context.Contexts.Add(contextEntity);
        await context.SaveChangesAsync();

        _logger.LogInformation("Created context with ID {ContextId} and name {Name}", contextEntity.Id, contextEntity.Name);

        await NotifyChangeAsync();

        return new ContextDto
        {
            Id = contextEntity.Id,
            Name = contextEntity.Name,
            DisplayName = contextEntity.DisplayName,
            Description = contextEntity.Description,
            Icon = contextEntity.Icon,
            IsActive = contextEntity.IsActive,
            SortOrder = contextEntity.SortOrder
        };
    }

    public async Task<ContextDto> UpdateAsync(int id, UpdateContextDto dto)
    {
        using var context = _contextFactory.CreateDbContext();
        var contextEntity = await context.Contexts.FindAsync(id);
        if (contextEntity == null)
        {
            throw new EntityNotFoundException("Context", id);
        }

        // Validate Name is unique (case-insensitive, excluding current context)
        var nameExists = await context.Contexts
            .AnyAsync(c => c.Id != id && c.Name.ToLower() == dto.Name.ToLower());
        if (nameExists)
        {
            throw new InvalidOperationException($"A context with the name '{dto.Name}' already exists.");
        }

        // Auto-generate DisplayName if not provided
        var displayName = dto.DisplayName;
        if (string.IsNullOrWhiteSpace(displayName))
        {
            displayName = dto.Name.StartsWith("@") ? dto.Name : $"@{dto.Name}";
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

        await context.SaveChangesAsync();

        _logger.LogInformation("Updated context with ID {ContextId}", id);

        await NotifyChangeAsync();

        return new ContextDto
        {
            Id = contextEntity.Id,
            Name = contextEntity.Name,
            DisplayName = contextEntity.DisplayName,
            Description = contextEntity.Description,
            Icon = contextEntity.Icon,
            IsActive = contextEntity.IsActive,
            SortOrder = contextEntity.SortOrder
        };
    }

    public async Task DeleteAsync(int id)
    {
        using var context = _contextFactory.CreateDbContext();
        var contextEntity = await context.Contexts.FindAsync(id);
        if (contextEntity == null)
        {
            throw new EntityNotFoundException("Context", id);
        }

        // Explicitly set ContextId to null on related action items
        // This is done explicitly rather than relying on database cascade behavior
        // to ensure it works correctly across all database providers (including in-memory for testing)
        var affectedActionItems = await context.ActionItems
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

        context.Contexts.Remove(contextEntity);
        await context.SaveChangesAsync();

        _logger.LogInformation("Deleted context with ID {ContextId} and name {Name}", id, contextEntity.Name);

        await NotifyChangeAsync();
    }

    public async Task ReorderAsync(List<int> contextIds)
    {
        if (contextIds == null || contextIds.Count == 0)
        {
            throw new ArgumentException("Context IDs list cannot be null or empty.", nameof(contextIds));
        }

        using var context = _contextFactory.CreateDbContext();

        // Validate all IDs exist
        var existingIds = await context.Contexts
            .Where(c => contextIds.Contains(c.Id))
            .Select(c => c.Id)
            .ToListAsync();

        if (existingIds.Count != contextIds.Count)
        {
            var missingIds = contextIds.Except(existingIds).ToList();
            throw new EntityNotFoundException($"One or more contexts not found. Missing IDs: {string.Join(", ", missingIds)}");
        }

        // Update SortOrder for each context based on position in list
        for (int i = 0; i < contextIds.Count; i++)
        {
            var contextEntity = await context.Contexts.FindAsync(contextIds[i]);
            if (contextEntity != null)
            {
                contextEntity.SortOrder = i + 1;
            }
        }

        await context.SaveChangesAsync();

        _logger.LogInformation("Reordered {Count} contexts", contextIds.Count);

        await NotifyChangeAsync();
    }
}
