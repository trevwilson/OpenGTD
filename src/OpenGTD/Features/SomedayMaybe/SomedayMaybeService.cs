using OpenGTD.Features.Actions;
using OpenGTD.Shared.Exceptions;
using OpenGTD.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace OpenGTD.Features.SomedayMaybe;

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

    public async Task<List<SomedayMaybeItem>> GetAllAsync(string? category = null)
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

    public async Task<List<SomedayMaybeItem>> GetItemsDueForReviewAsync()
    {
        var today = DateTime.UtcNow.Date;

        return await _context.SomedayMaybeItems
            .Where(s => s.ReviewDate != null && s.ReviewDate.Value.Date <= today)
            .OrderBy(s => s.ReviewDate)
            .ThenBy(s => s.CreatedAt)
            .ToListAsync();
    }

    public async Task<SomedayMaybeItem?> GetByIdAsync(Guid id)
    {
        return await _context.SomedayMaybeItems.FindAsync(id);
    }

    public async Task<SomedayMaybeItem> CreateAsync(SomedayMaybeItem input)
    {
        var item = new SomedayMaybeItem
        {
            Title = input.Title,
            Description = input.Description,
            Category = input.Category,
            ReviewDate = input.ReviewDate
        };

        _context.SomedayMaybeItems.Add(item);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Created someday/maybe item with ID {ItemId}", item.Id);

        return item;
    }

    public async Task<SomedayMaybeItem> UpdateAsync(Guid id, SomedayMaybeItem input)
    {
        var item = await _context.SomedayMaybeItems.FindAsync(id);
        if (item == null)
        {
            throw new EntityNotFoundException("SomedayMaybeItem", id);
        }

        item.Title = input.Title;
        item.Description = input.Description;
        item.Category = input.Category;
        item.ReviewDate = input.ReviewDate;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Updated someday/maybe item with ID {ItemId}", id);

        return item;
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

    public async Task<ActionItem> ConvertToActionAsync(Guid id, ConvertSomedayMaybeToActionDto dto)
    {
        var item = await _context.SomedayMaybeItems.FindAsync(id);
        if (item == null)
        {
            throw new EntityNotFoundException("SomedayMaybeItem", id);
        }

        // Create action item using the service
        var actionInput = new ActionItem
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

        var createdAction = await _actionService.CreateAsync(actionInput);

        // Delete the someday/maybe item
        _context.SomedayMaybeItems.Remove(item);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Converted someday/maybe item {ItemId} ({Title}) to action item {ActionId}",
            id, item.Title, createdAction.Id);

        return createdAction;
    }
}
