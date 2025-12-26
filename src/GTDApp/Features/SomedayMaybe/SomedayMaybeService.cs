using GTDApp.Features.Actions;
using GTDApp.Shared;
using GTDApp.Shared.Exceptions;
using GTDApp.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GTDApp.Features.SomedayMaybe;

public class SomedayMaybeService : ISomedayMaybeService
{
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly ILogger<SomedayMaybeService> _logger;
    private readonly IActionService _actionService;

    public event Func<Task>? OnChange;

    public SomedayMaybeService(
        IDbContextFactory<GTDDbContext> contextFactory,
        ILogger<SomedayMaybeService> logger,
        IActionService actionService)
    {
        _contextFactory = contextFactory;
        _logger = logger;
        _actionService = actionService;
    }

    private async Task NotifyChangeAsync()
    {
        if (OnChange != null)
        {
            await OnChange.Invoke();
        }
    }

    public async Task<List<SomedayMaybeItemDto>> GetAllAsync(string? category = null)
    {
        using var context = _contextFactory.CreateDbContext();

        var query = context.SomedayMaybeItems.AsQueryable();

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(s => s.Category == category);
        }

        return await query
            .OrderBy(s => s.Category ?? "zzz") // Items without category go to the end
            .ThenBy(s => s.ReviewDate ?? DateTime.MaxValue) // Items without review date go to the end
            .ThenBy(s => s.CreatedAt)
            .Select(s => new SomedayMaybeItemDto
            {
                Id = s.Id,
                Title = s.Title,
                Description = s.Description,
                Category = s.Category,
                ReviewDate = s.ReviewDate,
                CreatedAt = s.CreatedAt,
                ModifiedAt = s.ModifiedAt
            })
            .ToListAsync();
    }

    public async Task<List<string>> GetCategoriesAsync()
    {
        using var context = _contextFactory.CreateDbContext();

        return await context.SomedayMaybeItems
            .Where(s => s.Category != null && s.Category != string.Empty)
            .Select(s => s.Category!)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();
    }

    public async Task<List<SomedayMaybeItemDto>> GetItemsDueForReviewAsync()
    {
        using var context = _contextFactory.CreateDbContext();
        var today = DateTime.UtcNow.Date;

        return await context.SomedayMaybeItems
            .Where(s => s.ReviewDate != null && s.ReviewDate.Value.Date <= today)
            .OrderBy(s => s.ReviewDate)
            .ThenBy(s => s.CreatedAt)
            .Select(s => new SomedayMaybeItemDto
            {
                Id = s.Id,
                Title = s.Title,
                Description = s.Description,
                Category = s.Category,
                ReviewDate = s.ReviewDate,
                CreatedAt = s.CreatedAt,
                ModifiedAt = s.ModifiedAt
            })
            .ToListAsync();
    }

    public async Task<SomedayMaybeItemDto?> GetByIdAsync(int id)
    {
        using var context = _contextFactory.CreateDbContext();

        var item = await context.SomedayMaybeItems.FindAsync(id);
        if (item == null)
        {
            return null;
        }

        return new SomedayMaybeItemDto
        {
            Id = item.Id,
            Title = item.Title,
            Description = item.Description,
            Category = item.Category,
            ReviewDate = item.ReviewDate,
            CreatedAt = item.CreatedAt,
            ModifiedAt = item.ModifiedAt
        };
    }

    public async Task<SomedayMaybeItemDto> CreateAsync(UpdateSomedayMaybeDto dto)
    {
        using var context = _contextFactory.CreateDbContext();

        var item = new SomedayMaybeItem
        {
            Title = dto.Title,
            Description = dto.Description,
            Category = dto.Category,
            ReviewDate = dto.ReviewDate
        };

        context.SomedayMaybeItems.Add(item);
        await context.SaveChangesAsync();

        _logger.LogInformation("Created someday/maybe item with ID {ItemId}", item.Id);

        await NotifyChangeAsync();

        return new SomedayMaybeItemDto
        {
            Id = item.Id,
            Title = item.Title,
            Description = item.Description,
            Category = item.Category,
            ReviewDate = item.ReviewDate,
            CreatedAt = item.CreatedAt,
            ModifiedAt = item.ModifiedAt
        };
    }

    public async Task<SomedayMaybeItemDto> UpdateAsync(int id, UpdateSomedayMaybeDto dto)
    {
        using var context = _contextFactory.CreateDbContext();
        var item = await context.SomedayMaybeItems.FindAsync(id);
        if (item == null)
        {
            throw new EntityNotFoundException("SomedayMaybeItem", id);
        }

        item.Title = dto.Title;
        item.Description = dto.Description;
        item.Category = dto.Category;
        item.ReviewDate = dto.ReviewDate;
        // ModifiedAt is set automatically by BaseEntity

        await context.SaveChangesAsync();

        _logger.LogInformation("Updated someday/maybe item with ID {ItemId}", id);

        await NotifyChangeAsync();

        return new SomedayMaybeItemDto
        {
            Id = item.Id,
            Title = item.Title,
            Description = item.Description,
            Category = item.Category,
            ReviewDate = item.ReviewDate,
            CreatedAt = item.CreatedAt,
            ModifiedAt = item.ModifiedAt
        };
    }

    public async Task DeleteAsync(int id)
    {
        using var context = _contextFactory.CreateDbContext();
        var item = await context.SomedayMaybeItems.FindAsync(id);
        if (item == null)
        {
            throw new EntityNotFoundException("SomedayMaybeItem", id);
        }

        context.SomedayMaybeItems.Remove(item);
        await context.SaveChangesAsync();

        _logger.LogInformation("Deleted someday/maybe item with ID {ItemId} and title {Title}", id, item.Title);

        await NotifyChangeAsync();
    }

    public async Task<ActionItemDto> ConvertToActionAsync(int id, ConvertSomedayMaybeToActionDto dto)
    {
        using var context = _contextFactory.CreateDbContext();
        var item = await context.SomedayMaybeItems.FindAsync(id);
        if (item == null)
        {
            throw new EntityNotFoundException("SomedayMaybeItem", id);
        }

        // Create action item using the service
        var actionDto = new ActionItemDto
        {
            Title = item.Title,
            Description = item.Description,
            ContextId = dto.ContextId,
            ProjectId = dto.ProjectId,
            IsNextAction = dto.IsNextAction,
            Priority = dto.Priority,
            EnergyLevel = dto.EnergyLevel,
            EstimatedMinutes = dto.EstimatedMinutes,
            StartDate = dto.StartDate,
            DueDate = dto.DueDate,
            Deadline = dto.Deadline,
            Status = ActionItemStatus.Active
        };

        var createdAction = await _actionService.CreateAsync(actionDto);

        // Delete the someday/maybe item
        context.SomedayMaybeItems.Remove(item);
        await context.SaveChangesAsync();

        _logger.LogInformation(
            "Converted someday/maybe item {ItemId} ({Title}) to action item {ActionId}",
            id, item.Title, createdAction.Id);

        await NotifyChangeAsync();

        return createdAction;
    }
}
