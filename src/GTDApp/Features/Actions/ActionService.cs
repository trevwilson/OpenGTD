using FluentValidation;
using GTDApp.Features.Actions.Dependencies;
using GTDApp.Shared.Exceptions;
using GTDApp.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GTDApp.Features.Actions;

public class ActionService : IActionService
{
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly IValidator<ActionItemDto> _validator;
    private readonly ILogger<ActionService> _logger;

    public event Func<Task>? OnChange;

    public ActionService(
        IDbContextFactory<GTDDbContext> contextFactory,
        IValidator<ActionItemDto> validator,
        ILogger<ActionService> logger)
    {
        _contextFactory = contextFactory;
        _validator = validator;
        _logger = logger;
    }

    private async Task NotifyChangeAsync()
    {
        if (OnChange != null)
        {
            await OnChange.Invoke();
        }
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
            ProjectId = filter.ProjectId,
            SearchText = filter.SearchText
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
            .Include(a => a.Dependents)
                .ThenInclude(d => d.DependentTask)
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
                (a.Description != null && a.Description.ToLower().Contains(searchLower)) ||
                (a.Context != null && a.Context.Name.ToLower().Contains(searchLower)) ||
                (a.Project != null && a.Project.Title.ToLower().Contains(searchLower)));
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
        var results = actions.Select(a => MapToDto(a)).ToList();

        _logger.LogInformation("Found {Count} next actions", results.Count);
        return results;
    }

    public async Task<ActionItemDto?> GetByIdAsync(Guid id)
    {
        using var context = _contextFactory.CreateDbContext();
        var action = await context.ActionItems
            .Include(a => a.Context)
            .Include(a => a.Project)
            .Include(a => a.Prerequisites)
                .ThenInclude(p => p.PrerequisiteTask)
            .Include(a => a.Dependents)
                .ThenInclude(d => d.DependentTask)
            .FirstOrDefaultAsync(a => a.Id == id);

        return action == null ? null : MapToDto(action);
    }

    public async Task<ActionItemDto> CreateAsync(ActionItemDto dto)
    {
        _logger.LogInformation("Creating new action item: {Title}", dto.Title);

        // Validate before persisting
        await _validator.ValidateAndThrowAsync(dto);

        using var context = _contextFactory.CreateDbContext();
        var action = new ActionItem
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
            .Include(a => a.Prerequisites)
                .ThenInclude(p => p.PrerequisiteTask)
            .Include(a => a.Dependents)
                .ThenInclude(d => d.DependentTask)
            .FirstOrDefaultAsync(a => a.Id == action.Id);

        _logger.LogInformation("Action item {Id} created successfully", action!.Id);
        await NotifyChangeAsync();
        return MapToDto(action);
    }

    public async Task<ActionItemDto> UpdateAsync(Guid id, ActionItemDto dto)
    {
        _logger.LogInformation("Updating action item {Id}", id);

        // Validate before persisting
        await _validator.ValidateAndThrowAsync(dto);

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
        await NotifyChangeAsync();
        return MapToDto(action);
    }

    public async Task CompleteAsync(Guid id)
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
        action.IsNextAction = false;

        await context.SaveChangesAsync();

        _logger.LogInformation("Action item {Id} marked as completed", id);
        await NotifyChangeAsync();
    }

    private static ActionItemDto MapToDto(ActionItem action)
    {
        var dto = new ActionItemDto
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
            CompletedAt = action.CompletedAt,
            Prerequisites = action.Prerequisites.Select(p => new TaskDependencyDto
            {
                DependentTaskId = p.DependentTaskId,
                DependentTaskTitle = action.Title,
                PrerequisiteTaskId = p.PrerequisiteTaskId,
                PrerequisiteTaskTitle = p.PrerequisiteTask.Title,
                CreatedAt = p.CreatedAt
            }).ToList(),
            Dependents = action.Dependents.Select(d => new TaskDependencyDto
            {
                DependentTaskId = d.DependentTaskId,
                DependentTaskTitle = d.DependentTask.Title,
                PrerequisiteTaskId = d.PrerequisiteTaskId,
                PrerequisiteTaskTitle = action.Title,
                CreatedAt = d.CreatedAt
            }).ToList()
        };

        // Calculate IsBlocked: true if any prerequisite is not completed
        dto.IsBlocked = dto.Prerequisites.Count != 0 &&
            action.Prerequisites.Any(p => p.PrerequisiteTask.Status != ActionItemStatus.Completed);

        return dto;
    }

    // Dependency management methods

    public async Task<TaskDependencyDto> AddDependencyAsync(Guid dependentTaskId, Guid prerequisiteTaskId)
    {
        _logger.LogInformation("Adding dependency: Task {DependentId} depends on Task {PrerequisiteId}",
            dependentTaskId, prerequisiteTaskId);

        // Validation
        if (dependentTaskId == prerequisiteTaskId)
        {
            throw new DependencyValidationException("A task cannot depend on itself.");
        }

        using var context = _contextFactory.CreateDbContext();

        // Check if tasks exist
        var dependentTask = await context.ActionItems.FindAsync(dependentTaskId);
        if (dependentTask == null)
        {
            throw new EntityNotFoundException("ActionItem", dependentTaskId);
        }

        var prerequisiteTask = await context.ActionItems.FindAsync(prerequisiteTaskId);
        if (prerequisiteTask == null)
        {
            throw new EntityNotFoundException("ActionItem", prerequisiteTaskId);
        }

        // Check if dependency already exists
        var existingDependency = await context.TaskDependencies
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

        context.TaskDependencies.Add(dependency);
        await context.SaveChangesAsync();

        _logger.LogInformation("Dependency added successfully: Task {DependentId} -> Task {PrerequisiteId}",
            dependentTaskId, prerequisiteTaskId);

        await NotifyChangeAsync();

        return new TaskDependencyDto
        {
            DependentTaskId = dependentTaskId,
            DependentTaskTitle = dependentTask.Title,
            PrerequisiteTaskId = prerequisiteTaskId,
            PrerequisiteTaskTitle = prerequisiteTask.Title,
            CreatedAt = dependency.CreatedAt
        };
    }

    public async Task RemoveDependencyAsync(Guid dependentTaskId, Guid prerequisiteTaskId)
    {
        _logger.LogInformation("Removing dependency: Task {DependentId} -> Task {PrerequisiteId}",
            dependentTaskId, prerequisiteTaskId);

        using var context = _contextFactory.CreateDbContext();
        var dependency = await context.TaskDependencies
            .FirstOrDefaultAsync(td => td.DependentTaskId == dependentTaskId &&
                                       td.PrerequisiteTaskId == prerequisiteTaskId);

        if (dependency == null)
        {
            throw new EntityNotFoundException("TaskDependency",
                $"DependentTaskId={dependentTaskId}, PrerequisiteTaskId={prerequisiteTaskId}");
        }

        context.TaskDependencies.Remove(dependency);
        await context.SaveChangesAsync();

        _logger.LogInformation("Dependency removed successfully: Task {DependentId} -> Task {PrerequisiteId}",
            dependentTaskId, prerequisiteTaskId);

        await NotifyChangeAsync();
    }

    public async Task<List<TaskDependencyDto>> GetDependenciesAsync(Guid taskId)
    {
        using var context = _contextFactory.CreateDbContext();

        // Get all dependencies where this task is either the dependent or prerequisite
        var dependencies = await context.TaskDependencies
            .Include(td => td.DependentTask)
            .Include(td => td.PrerequisiteTask)
            .Where(td => td.DependentTaskId == taskId || td.PrerequisiteTaskId == taskId)
            .ToListAsync();

        return dependencies.Select(d => new TaskDependencyDto
        {
            DependentTaskId = d.DependentTaskId,
            DependentTaskTitle = d.DependentTask.Title,
            PrerequisiteTaskId = d.PrerequisiteTaskId,
            PrerequisiteTaskTitle = d.PrerequisiteTask.Title,
            CreatedAt = d.CreatedAt
        }).ToList();
    }

    public async Task<bool> DetectCircularDependencyAsync(Guid taskId1, Guid taskId2)
    {
        // Check if adding taskId1 -> taskId2 would create a cycle
        // This means checking if there's already a path from taskId2 to taskId1
        // If taskId2 can reach taskId1, then adding taskId1 -> taskId2 would create: taskId1 -> taskId2 -> ... -> taskId1 (cycle)

        using var context = _contextFactory.CreateDbContext();

        // Load all dependencies upfront for efficiency
        var allDependencies = await context.TaskDependencies
            .Select(td => new { td.DependentTaskId, td.PrerequisiteTaskId })
            .ToListAsync();

        // Build adjacency list: for each task (DependentTaskId), what are its prerequisites (PrerequisiteTaskId)
        // Example: If we have 1 -> 2 (task 2 depends on task 1), then:
        //   DependentTaskId = 2, PrerequisiteTaskId = 1
        //   prerequisitesMap[2] = [1]
        var prerequisitesMap = allDependencies
            .GroupBy(td => td.DependentTaskId)
            .ToDictionary(g => g.Key, g => g.Select(td => td.PrerequisiteTaskId).ToList());

        // Use BFS to check if taskId2 can reach taskId1 through existing dependencies
        // Start from taskId2 and traverse backwards through prerequisites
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
            // Follow the dependency chain backwards: if A depends on B, then B is a prerequisite of A
            if (prerequisitesMap.TryGetValue(currentTaskId, out var prerequisites))
            {
                foreach (var prerequisiteId in prerequisites)
                {
                    // Only enqueue if not already visited
                    if (!visited.Contains(prerequisiteId))
                    {
                        queue.Enqueue(prerequisiteId);
                    }
                }
            }
        }

        // No cycle detected - taskId2 cannot reach taskId1
        return false;
    }
}
