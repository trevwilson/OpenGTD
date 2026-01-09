namespace GTDApp.Features.Actions;

/// <summary>
/// Represents a dependency relationship between two tasks.
/// </summary>
public class TaskDependencyDto
{
    public Guid DependentTaskId { get; set; }
    public string DependentTaskTitle { get; set; } = string.Empty;
    public Guid PrerequisiteTaskId { get; set; }
    public string PrerequisiteTaskTitle { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
