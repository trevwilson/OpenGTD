using OpenGTD.Features.Actions.Dependencies;

namespace OpenGTD.Features.Actions;

public interface IActionService
{
    Task<List<ActionItem>> GetNextActionsAsync();
    Task<List<ActionItem>> GetNextActionsAsync(ActionFilterDto filter);
    Task<List<ActionItem>> GetAllActionsAsync(ActionFilterDto filter);
    Task<ActionItem?> GetByIdAsync(Guid id);
    Task<ActionItem> CreateAsync(ActionItem input);
    Task<ActionItem> UpdateAsync(Guid id, ActionItem input);
    Task CompleteAsync(Guid id);

    // Dependency management
    Task<TaskDependency> AddDependencyAsync(Guid dependentTaskId, Guid prerequisiteTaskId);
    Task RemoveDependencyAsync(Guid dependentTaskId, Guid prerequisiteTaskId);
    Task<List<TaskDependency>> GetDependenciesAsync(Guid taskId);
    Task<List<TaskDependency>> GetAllDependenciesAsync();
    Task<bool> DetectCircularDependencyAsync(Guid taskId1, Guid taskId2);
}
