using FluentValidation;
using OpenGTD.Features.Actions.Dependencies;
using OpenGTD.Shared.Exceptions;
using OpenGTD.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace OpenGTD.Features.Actions;

public class ActionService : IActionService
{
    private readonly GTDDbContext _context;
    private readonly IValidator<ActionItem> _validator;
    private readonly ILogger<ActionService> _logger;

    public ActionService(
        GTDDbContext context,
        IValidator<ActionItem> validator,
        ILogger<ActionService> logger)
    {
        _context = context;
        _validator = validator;
        _logger = logger;
    }

    public async Task<List<ActionItem>> GetNextActionsAsync()
    {
        return await GetNextActionsAsync(new ActionFilterDto());
    }

    public async Task<List<ActionItem>> GetNextActionsAsync(ActionFilterDto filter)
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
            ProjectId = filter.ProjectId,
            SearchText = filter.SearchText
        };

        return await GetActionsInternalAsync(nextActionFilter);
    }

    public async Task<List<ActionItem>> GetAllActionsAsync(ActionFilterDto filter)
    {
        return await GetActionsInternalAsync(filter);
    }

    private async Task<List<ActionItem>> GetActionsInternalAsync(ActionFilterDto filter)
    {
        _logger.LogInformation("Getting actions with filter: {@Filter}", filter);

        var query = _context.ActionItems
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

        if (!string.IsNullOrWhiteSpace(filter.SearchText))
        {
            // ToLower pattern required for EF Core/SQLite translation
#pragma warning disable CA1862
            var searchLower = filter.SearchText.ToLower();
            query = query.Where(a =>
                a.Title.ToLower().Contains(searchLower) ||
                (a.Description != null && a.Description.ToLower().Contains(searchLower)));
#pragma warning restore CA1862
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

        var actions = await query.ToListAsync();

        _logger.LogInformation("Found {Count} actions", actions.Count);
        return actions;
    }

    public async Task<ActionItem?> GetByIdAsync(Guid id)
    {
        return await _context.ActionItems.FindAsync(id);
    }

    public async Task<ActionItem> CreateAsync(ActionItem input)
    {
        _logger.LogInformation("Creating new action item: {Title}", input.Title);

        // Validate before persisting
        await _validator.ValidateAndThrowAsync(input);

        var action = new ActionItem
        {
            Id = input.Id != Guid.Empty ? input.Id : Guid.NewGuid(),
            Title = input.Title,
            Description = input.Description,
            ContextId = input.ContextId,
            ProjectId = input.ProjectId,
            Status = input.Status != default ? input.Status : ActionItemStatus.Active,
            Priority = input.Priority,
            EnergyLevel = input.EnergyLevel,
            EstimatedMinutes = input.EstimatedMinutes,
            StartDate = input.StartDate,
            DueDate = input.DueDate,
            Deadline = input.Deadline,
            CompletedAt = input.CompletedAt,
            IsNextAction = input.IsNextAction,
            WaitingFor = input.WaitingFor,
            WaitingStartedAt = input.WaitingStartedAt,
            RecurrencePatternId = input.RecurrencePatternId
        };

        if (input.CreatedAt != default)
        {
            action.CreatedAt = input.CreatedAt;
        }

        _context.ActionItems.Add(action);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Action item {Id} created successfully", action.Id);
        return action;
    }

    public async Task<ActionItem> UpdateAsync(Guid id, ActionItem input)
    {
        _logger.LogInformation("Updating action item {Id}", id);

        // Validate before persisting
        await _validator.ValidateAndThrowAsync(input);

        var action = await _context.ActionItems.FindAsync(id);
        if (action == null)
        {
            throw new EntityNotFoundException("ActionItem", id);
        }

        action.Title = input.Title;
        action.Description = input.Description;
        action.ContextId = input.ContextId;
        action.ProjectId = input.ProjectId;
        action.Status = input.Status;
        action.Priority = input.Priority;
        action.EnergyLevel = input.EnergyLevel;
        action.EstimatedMinutes = input.EstimatedMinutes;
        action.StartDate = input.StartDate;
        action.DueDate = input.DueDate;
        action.Deadline = input.Deadline;
        action.CompletedAt = input.CompletedAt;
        action.IsNextAction = input.IsNextAction;
        action.WaitingFor = input.WaitingFor;
        action.WaitingStartedAt = input.WaitingStartedAt;
        action.RecurrencePatternId = input.RecurrencePatternId;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Action item {Id} updated successfully", id);
        return action;
    }

    public async Task CompleteAsync(Guid id)
    {
        _logger.LogInformation("Completing action item {Id}", id);

        var action = await _context.ActionItems.FindAsync(id);
        if (action == null)
        {
            _logger.LogWarning("Attempted to complete non-existent action item {Id}", id);
            throw new EntityNotFoundException("ActionItem", id);
        }

        action.Status = ActionItemStatus.Completed;
        action.CompletedAt = DateTime.UtcNow;
        action.IsNextAction = false;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Action item {Id} marked as completed", id);

    }

    // Dependency management methods

    public async Task<TaskDependency> AddDependencyAsync(Guid dependentTaskId, Guid prerequisiteTaskId)
    {
        _logger.LogInformation("Adding dependency: Task {DependentId} depends on Task {PrerequisiteId}",
            dependentTaskId, prerequisiteTaskId);

        // Validation
        if (dependentTaskId == prerequisiteTaskId)
        {
            throw new DependencyValidationException("A task cannot depend on itself.");
        }

        // Check if tasks exist
        var dependentTask = await _context.ActionItems.FindAsync(dependentTaskId);
        if (dependentTask == null)
        {
            throw new EntityNotFoundException("ActionItem", dependentTaskId);
        }

        var prerequisiteTask = await _context.ActionItems.FindAsync(prerequisiteTaskId);
        if (prerequisiteTask == null)
        {
            throw new EntityNotFoundException("ActionItem", prerequisiteTaskId);
        }

        // Check if dependency already exists
        var existingDependency = await _context.TaskDependencies
            .FirstOrDefaultAsync(td => td.DependentTaskId == dependentTaskId &&
                                       td.PrerequisiteTaskId == prerequisiteTaskId);
        if (existingDependency != null)
        {
            throw new DependencyValidationException("This dependency already exists.");
        }

        // Check for circular dependency
        var wouldCreateCycle = await DetectCircularDependencyAsync(dependentTaskId, prerequisiteTaskId);
        if (wouldCreateCycle)
        {
            throw new DependencyValidationException(
                "Adding this dependency would create a circular dependency. " +
                "Task dependencies must form a directed acyclic graph (DAG).");
        }

        // Create the dependency
        var dependency = new TaskDependency
        {
            DependentTaskId = dependentTaskId,
            PrerequisiteTaskId = prerequisiteTaskId,
            CreatedAt = DateTime.UtcNow
        };

        _context.TaskDependencies.Add(dependency);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Dependency added successfully: Task {DependentId} -> Task {PrerequisiteId}",
            dependentTaskId, prerequisiteTaskId);

        return dependency;
    }

    public async Task RemoveDependencyAsync(Guid dependentTaskId, Guid prerequisiteTaskId)
    {
        _logger.LogInformation("Removing dependency: Task {DependentId} -> Task {PrerequisiteId}",
            dependentTaskId, prerequisiteTaskId);

        var dependency = await _context.TaskDependencies
            .FirstOrDefaultAsync(td => td.DependentTaskId == dependentTaskId &&
                                       td.PrerequisiteTaskId == prerequisiteTaskId);

        if (dependency == null)
        {
            throw new EntityNotFoundException("TaskDependency",
                $"DependentTaskId={dependentTaskId}, PrerequisiteTaskId={prerequisiteTaskId}");
        }

        _context.TaskDependencies.Remove(dependency);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Dependency removed successfully: Task {DependentId} -> Task {PrerequisiteId}",
            dependentTaskId, prerequisiteTaskId);
    }

    public async Task<List<TaskDependency>> GetDependenciesAsync(Guid taskId)
    {
        // Get all dependencies where this task is either the dependent or prerequisite
        return await _context.TaskDependencies
            .Where(td => td.DependentTaskId == taskId || td.PrerequisiteTaskId == taskId)
            .ToListAsync();
    }

    public async Task<List<TaskDependency>> GetAllDependenciesAsync()
    {
        return await _context.TaskDependencies.ToListAsync();
    }

    public async Task<bool> DetectCircularDependencyAsync(Guid taskId1, Guid taskId2)
    {
        // Check if adding taskId1 -> taskId2 would create a cycle
        // This means checking if there's already a path from taskId2 to taskId1
        // If taskId2 can reach taskId1, then adding taskId1 -> taskId2 would create: taskId1 -> taskId2 -> ... -> taskId1 (cycle)

        // Load all dependencies upfront for efficiency
        var allDependencies = await _context.TaskDependencies
            .Select(td => new { td.DependentTaskId, td.PrerequisiteTaskId })
            .ToListAsync();

        // Build adjacency list: for each task (DependentTaskId), what are its prerequisites (PrerequisiteTaskId)
        var prerequisitesMap = allDependencies
            .GroupBy(td => td.DependentTaskId)
            .ToDictionary(g => g.Key, g => g.Select(td => td.PrerequisiteTaskId).ToList());

        // Use BFS to check if taskId2 can reach taskId1 through existing dependencies
        var visited = new HashSet<Guid>();
        var queue = new Queue<Guid>();
        queue.Enqueue(taskId2);

        while (queue.Count > 0)
        {
            var currentTaskId = queue.Dequeue();

            // Check if we've reached the target BEFORE marking as visited
            if (currentTaskId == taskId1)
            {
                // Found a path from taskId2 to taskId1, which would create a cycle
                return true;
            }

            // Skip if already visited (prevents infinite loops)
            if (visited.Contains(currentTaskId))
            {
                continue;
            }

            visited.Add(currentTaskId);

            // Get all tasks that currentTaskId depends on (prerequisites)
            if (prerequisitesMap.TryGetValue(currentTaskId, out var prerequisites))
            {
                foreach (var prerequisiteId in prerequisites)
                {
                    if (!visited.Contains(prerequisiteId))
                    {
                        queue.Enqueue(prerequisiteId);
                    }
                }
            }
        }

        // No cycle detected
        return false;
    }
}
