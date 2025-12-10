namespace GTDApp.Application.DTOs;

/// <summary>
/// Represents a dependency relationship between two tasks.
/// </summary>
public class TaskDependencyDto
{
    public int DependentTaskId { get; set; }
    public string DependentTaskTitle { get; set; } = string.Empty;
    public int PrerequisiteTaskId { get; set; }
    public string PrerequisiteTaskTitle { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

