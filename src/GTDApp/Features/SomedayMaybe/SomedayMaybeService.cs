using GTDApp.Features.Actions;
using GTDApp.Shared.Exceptions;
using GTDApp.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GTDApp.Features.SomedayMaybe;

public class SomedayMaybeService : ISomedayMaybeService
{
    private readonly GTDDbContext _context;
    private readonly ILogger<SomedayMaybeService> _logger;
    private readonly IActionService _actionService;

    public SomedayMaybeService(
        GTDDbContext context,
        ILogger<SomedayMaybeService> logger,
        IActionService actionService)
    {
        _context = context;
        _logger = logger;
        _actionService = actionService;
    }

    public async Task<List<SomedayMaybeItemDto>> GetAllAsync(string? category = null)
    {
        

        var query = _context.SomedayMaybeItems.AsQueryable();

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
        

        return await _context.SomedayMaybeItems
            .Where(s => s.Category != null && s.Category != string.Empty)
            .Select(s => s.Category!)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();
    }

    public async Task<List<SomedayMaybeItemDto>> GetItemsDueForReviewAsync()
    {
        
        var today = DateTime.UtcNow.Date;

        return await _context.SomedayMaybeItems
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

    public async Task<SomedayMaybeItemDto?> GetByIdAsync(Guid id)
    {
        

        var item = await _context.SomedayMaybeItems.FindAsync(id);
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
        

        var item = new SomedayMaybeItem
        {
            Title = dto.Title,
            Description = dto.Description,
            Category = dto.Category,
            ReviewDate = dto.ReviewDate
        };

        _context.SomedayMaybeItems.Add(item);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Created someday/maybe item with ID {ItemId}", item.Id);

        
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

    public async Task<SomedayMaybeItemDto> UpdateAsync(Guid id, UpdateSomedayMaybeDto dto)
    {
        
        var item = await _context.SomedayMaybeItems.FindAsync(id);
        if (item == null)
        {
            throw new EntityNotFoundException("SomedayMaybeItem", id);
        }

        item.Title = dto.Title;
        item.Description = dto.Description;
        item.Category = dto.Category;
        item.ReviewDate = dto.ReviewDate;
        // ModifiedAt is set automatically by BaseEntity

        await _context.SaveChangesAsync();

        _logger.LogInformation("Updated someday/maybe item with ID {ItemId}", id);

        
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

    public async Task DeleteAsync(Guid id)
    {
        
        var item = await _context.SomedayMaybeItems.FindAsync(id);
        if (item == null)
        {
            throw new EntityNotFoundException("SomedayMaybeItem", id);
        }

        _context.SomedayMaybeItems.Remove(item);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Deleted someday/maybe item with ID {ItemId} and title {Title}", id, item.Title);

            }

    public async Task<ActionItemDto> ConvertToActionAsync(Guid id, ConvertSomedayMaybeToActionDto dto)
    {
        
        var item = await _context.SomedayMaybeItems.FindAsync(id);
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
        _context.SomedayMaybeItems.Remove(item);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Converted someday/maybe item {ItemId} ({Title}) to action item {ActionId}",
            id, item.Title, createdAction.Id);

        
        return createdAction;
    }
}
