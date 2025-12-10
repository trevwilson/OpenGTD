using GTDApp.Application.Common.Exceptions;
using GTDApp.Application.DTOs;
using GTDApp.Application.Interfaces;
using GTDApp.Domain.Enums;
using GTDApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GTDApp.Infrastructure.Services;

public class ActionService : IActionService
{
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly ILogger<ActionService> _logger;

    public ActionService(IDbContextFactory<GTDDbContext> contextFactory, ILogger<ActionService> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    public async Task<List<ActionItemDto>> GetNextActionsAsync()
    {
        return await GetNextActionsAsync(new ActionFilterDto());
    }

    public async Task<List<ActionItemDto>> GetNextActionsAsync(ActionFilterDto filter)
    {
        // Override the IsNextAction filter to true for Next Actions view
        var nextActionFilter = new ActionFilterDto
        {
            ContextId = filter.ContextId,
            Status = filter.Status,
            Priority = filter.Priority,
            EnergyLevel = filter.EnergyLevel,
            MaxEstimatedMinutes = filter.MaxEstimatedMinutes,
            IsNextAction = true, // Force this to true
            HasDeadline = filter.HasDeadline,
            ProjectId = filter.ProjectId
        };

        return await GetActionsInternalAsync(nextActionFilter);
    }

    public async Task<List<ActionItemDto>> GetAllActionsAsync(ActionFilterDto filter)
    {
        return await GetActionsInternalAsync(filter);
    }

    private async Task<List<ActionItemDto>> GetActionsInternalAsync(ActionFilterDto filter)
    {
        _logger.LogInformation("Getting actions with filter: {@Filter}", filter);

        using var context = _contextFactory.CreateDbContext();
        var query = context.ActionItems
            .Include(a => a.Context)
            .Include(a => a.Project)
            .Include(a => a.Prerequisites)
                .ThenInclude(p => p.PrerequisiteTask)
            .AsQueryable();

        // Apply status filter (default to Active if not specified)
        if (filter.Status.HasValue)
        {
            query = query.Where(a => a.Status == filter.Status.Value);
        }
        else
        {
            // Default to Active items only
            query = query.Where(a => a.Status == ActionItemStatus.Active);
        }

        // Respect start dates - don't show items that haven't started yet (only for active items)
        if (!filter.Status.HasValue || filter.Status.Value == ActionItemStatus.Active)
        {
            query = query.Where(a => a.StartDate == null || a.StartDate <= DateTime.UtcNow);
        }

        // Apply filters
        if (filter.ContextId.HasValue)
        {
            query = query.Where(a => a.ContextId == filter.ContextId.Value);
        }

        if (filter.Priority.HasValue)
        {
            query = query.Where(a => a.Priority == filter.Priority.Value);
        }

        if (filter.EnergyLevel.HasValue)
        {
            query = query.Where(a => a.EnergyLevel == filter.EnergyLevel.Value);
        }

        if (filter.MaxEstimatedMinutes.HasValue)
        {
            query = query.Where(a => a.EstimatedMinutes == null || a.EstimatedMinutes <= filter.MaxEstimatedMinutes.Value);
        }

        if (filter.IsNextAction.HasValue)
        {
            query = query.Where(a => a.IsNextAction == filter.IsNextAction.Value);
        }

        if (filter.HasDeadline.HasValue && filter.HasDeadline.Value)
        {
            query = query.Where(a => a.Deadline != null);
        }

        if (filter.ProjectId.HasValue)
        {
            query = query.Where(a => a.ProjectId == filter.ProjectId.Value);
        }

        // Filter out action items with incomplete prerequisites
        // Only show actions where all prerequisites are completed (or no prerequisites exist)
        // This ensures users only see actionable items they can actually work on
        query = query.Where(a => !a.Prerequisites.Any() || 
            a.Prerequisites.All(p => p.PrerequisiteTask.Status == ActionItemStatus.Completed));

        // Order by: deadline first (urgent), then priority, then created date
        query = query.OrderBy(a => a.Deadline.HasValue ? 0 : 1)
                     .ThenBy(a => a.Deadline)
                     .ThenByDescending(a => a.Priority)
                     .ThenBy(a => a.CreatedAt);

        var results = await query.Select(a => MapToDto(a)).ToListAsync();

        _logger.LogInformation("Found {Count} next actions", results.Count);
        return results;
    }

    public async Task<ActionItemDto?> GetByIdAsync(int id)
    {
        using var context = _contextFactory.CreateDbContext();
        var action = await context.ActionItems
            .Include(a => a.Context)
            .Include(a => a.Project)
            .FirstOrDefaultAsync(a => a.Id == id);

        return action == null ? null : MapToDto(action);
    }

    public async Task<ActionItemDto> CreateAsync(ActionItemDto dto)
    {
        _logger.LogInformation("Creating new action item: {Title}", dto.Title);

        using var context = _contextFactory.CreateDbContext();
        var action = new Domain.Entities.ActionItem
        {
            Title = dto.Title,
            Description = dto.Description,
            ContextId = dto.ContextId,
            ProjectId = dto.ProjectId,
            Status = dto.Status != default ? dto.Status : ActionItemStatus.Active,
            Priority = dto.Priority,
            EnergyLevel = dto.EnergyLevel,
            EstimatedMinutes = dto.EstimatedMinutes,
            StartDate = dto.StartDate,
            DueDate = dto.DueDate,
            Deadline = dto.Deadline,
            IsNextAction = dto.IsNextAction
        };

        context.ActionItems.Add(action);
        await context.SaveChangesAsync();

        // Reload with includes to get related data
        action = await context.ActionItems
            .Include(a => a.Context)
            .Include(a => a.Project)
            .FirstOrDefaultAsync(a => a.Id == action.Id);

        _logger.LogInformation("Action item {Id} created successfully", action!.Id);
        return MapToDto(action);
    }

    public async Task<ActionItemDto> UpdateAsync(int id, ActionItemDto dto)
    {
        _logger.LogInformation("Updating action item {Id}", id);

        using var context = _contextFactory.CreateDbContext();
        var action = await context.ActionItems.FindAsync(id);
        if (action == null)
        {
            throw new EntityNotFoundException("ActionItem", id);
        }

        action.Title = dto.Title;
        action.Description = dto.Description;
        action.ContextId = dto.ContextId;
        action.ProjectId = dto.ProjectId;
        action.Status = dto.Status;
        action.Priority = dto.Priority;
        action.EnergyLevel = dto.EnergyLevel;
        action.EstimatedMinutes = dto.EstimatedMinutes;
        action.StartDate = dto.StartDate;
        action.DueDate = dto.DueDate;
        action.Deadline = dto.Deadline;
        action.IsNextAction = dto.IsNextAction;

        await context.SaveChangesAsync();

        _logger.LogInformation("Action item {Id} updated successfully", id);
        return MapToDto(action);
    }

    public async Task CompleteAsync(int id)
    {
        _logger.LogInformation("Completing action item {Id}", id);

        using var context = _contextFactory.CreateDbContext();
        var action = await context.ActionItems.FindAsync(id);
        if (action == null)
        {
            _logger.LogWarning("Attempted to complete non-existent action item {Id}", id);
            throw new EntityNotFoundException("ActionItem", id);
        }

        action.Status = ActionItemStatus.Completed;
        action.CompletedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();

        _logger.LogInformation("Action item {Id} marked as completed", id);
    }

    private static ActionItemDto MapToDto(Domain.Entities.ActionItem action)
    {
        return new ActionItemDto
        {
            Id = action.Id,
            Title = action.Title,
            Description = action.Description,
            ContextId = action.ContextId,
            ContextName = action.Context?.Name,
            ProjectId = action.ProjectId,
            ProjectTitle = action.Project?.Title,
            Status = action.Status,
            Priority = action.Priority,
            EnergyLevel = action.EnergyLevel,
            EstimatedMinutes = action.EstimatedMinutes,
            StartDate = action.StartDate,
            DueDate = action.DueDate,
            Deadline = action.Deadline,
            IsNextAction = action.IsNextAction,
            CreatedAt = action.CreatedAt,
            CompletedAt = action.CompletedAt
        };
    }
}
