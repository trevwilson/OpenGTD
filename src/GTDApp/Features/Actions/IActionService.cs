namespace GTDApp.Features.Actions;

public interface IActionService
{
    event Func<Task>? OnChange;
    Task<List<ActionItemDto>> GetNextActionsAsync();
    Task<List<ActionItemDto>> GetNextActionsAsync(ActionFilterDto filter);
    Task<List<ActionItemDto>> GetAllActionsAsync(ActionFilterDto filter);
    Task<ActionItemDto?> GetByIdAsync(Guid id);
    Task<ActionItemDto> CreateAsync(ActionItemDto dto);
    Task<ActionItemDto> UpdateAsync(Guid id, ActionItemDto dto);
    Task CompleteAsync(Guid id);

    // Dependency management
    Task<TaskDependencyDto> AddDependencyAsync(Guid dependentTaskId, Guid prerequisiteTaskId);
    Task RemoveDependencyAsync(Guid dependentTaskId, Guid prerequisiteTaskId);
    Task<List<TaskDependencyDto>> GetDependenciesAsync(Guid taskId);
    Task<bool> DetectCircularDependencyAsync(Guid taskId1, Guid taskId2);
}
