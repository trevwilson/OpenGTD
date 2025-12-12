namespace GTDApp.Features.Actions;

public interface IActionService
{
    event Func<Task>? OnChange;
    Task<List<ActionItemDto>> GetNextActionsAsync();
    Task<List<ActionItemDto>> GetNextActionsAsync(ActionFilterDto filter);
    Task<List<ActionItemDto>> GetAllActionsAsync(ActionFilterDto filter);
    Task<ActionItemDto?> GetByIdAsync(int id);
    Task<ActionItemDto> CreateAsync(ActionItemDto dto);
    Task<ActionItemDto> UpdateAsync(int id, ActionItemDto dto);
    Task CompleteAsync(int id);

    // Dependency management
    Task<TaskDependencyDto> AddDependencyAsync(int dependentTaskId, int prerequisiteTaskId);
    Task RemoveDependencyAsync(int dependentTaskId, int prerequisiteTaskId);
    Task<List<TaskDependencyDto>> GetDependenciesAsync(int taskId);
    Task<bool> DetectCircularDependencyAsync(int taskId1, int taskId2);
}
