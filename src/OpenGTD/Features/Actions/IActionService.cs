using OpenGTD.Features.Actions.Dependencies;

namespace OpenGTD.Features.Actions;

/// <summary>
/// Service for managing GTD action items (next actions and tasks).
/// </summary>
public interface IActionService
{
    /// <summary>
    /// Gets all next actions (actions marked as IsNextAction = true and not completed).
    /// </summary>
    Task<List<ActionItem>> GetNextActionsAsync();

    /// <summary>
    /// Gets next actions filtered by the specified criteria.
    /// </summary>
    /// <param name="filter">Filter criteria for context, status, priority, etc.</param>
    Task<List<ActionItem>> GetNextActionsAsync(ActionFilterDto filter);

    /// <summary>
    /// Gets all actions matching the filter, regardless of IsNextAction status.
    /// </summary>
    /// <param name="filter">Filter criteria for context, status, priority, etc.</param>
    Task<List<ActionItem>> GetAllActionsAsync(ActionFilterDto filter);

    /// <summary>
    /// Gets an action item by ID.
    /// </summary>
    /// <param name="id">The action item ID.</param>
    /// <returns>The action item, or null if not found.</returns>
    Task<ActionItem?> GetByIdAsync(Guid id);

    /// <summary>
    /// Creates a new action item.
    /// </summary>
    /// <param name="input">The action item to create.</param>
    /// <returns>The created action item with assigned ID.</returns>
    Task<ActionItem> CreateAsync(ActionItem input);

    /// <summary>
    /// Updates an existing action item.
    /// </summary>
    /// <param name="id">The action item ID.</param>
    /// <param name="input">The updated action item data.</param>
    /// <returns>The updated action item.</returns>
    /// <remarks>Throws EntityNotFoundException if not found.</remarks>
    Task<ActionItem> UpdateAsync(Guid id, ActionItem input);

    /// <summary>
    /// Marks an action item as complete.
    /// </summary>
    /// <param name="id">The action item ID.</param>
    /// <remarks>Throws EntityNotFoundException if not found.</remarks>
    Task CompleteAsync(Guid id);

    // Dependency management

    /// <summary>
    /// Adds a dependency between two tasks (dependent task cannot start until prerequisite is complete).
    /// </summary>
    /// <param name="dependentTaskId">The task that depends on another.</param>
    /// <param name="prerequisiteTaskId">The task that must be completed first.</param>
    /// <returns>The created dependency.</returns>
    /// <exception cref="InvalidOperationException">If dependency would create a circular reference.</exception>
    Task<TaskDependency> AddDependencyAsync(Guid dependentTaskId, Guid prerequisiteTaskId);

    /// <summary>
    /// Removes a dependency between two tasks.
    /// </summary>
    /// <param name="dependentTaskId">The dependent task ID.</param>
    /// <param name="prerequisiteTaskId">The prerequisite task ID.</param>
    Task RemoveDependencyAsync(Guid dependentTaskId, Guid prerequisiteTaskId);

    /// <summary>
    /// Gets all dependencies for a task (both what it depends on and what depends on it).
    /// </summary>
    /// <param name="taskId">The task ID.</param>
    Task<List<TaskDependency>> GetDependenciesAsync(Guid taskId);

    /// <summary>
    /// Gets all task dependencies in the system.
    /// </summary>
    Task<List<TaskDependency>> GetAllDependenciesAsync();

    /// <summary>
    /// Checks if adding a dependency would create a circular reference.
    /// </summary>
    /// <param name="taskId1">First task ID.</param>
    /// <param name="taskId2">Second task ID.</param>
    /// <returns>True if a circular dependency would be created.</returns>
    Task<bool> DetectCircularDependencyAsync(Guid taskId1, Guid taskId2);
}
