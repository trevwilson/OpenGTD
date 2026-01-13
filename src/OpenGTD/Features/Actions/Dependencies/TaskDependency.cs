using System.Text.Json.Serialization;

namespace OpenGTD.Features.Actions.Dependencies;

/// <summary>
/// Represents a dependency relationship between two tasks.
/// The dependent task cannot be worked on until the prerequisite is completed.
/// </summary>
public class TaskDependency
{
    /// <summary>
    /// Unique identifier for this dependency relationship.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// The task that depends on another task being completed.
    /// </summary>
    public Guid DependentTaskId { get; set; }

    [JsonIgnore]
    public ActionItem DependentTask { get; set; } = null!;

    /// <summary>
    /// The task that must be completed first.
    /// </summary>
    public Guid PrerequisiteTaskId { get; set; }

    [JsonIgnore]
    public ActionItem PrerequisiteTask { get; set; } = null!;

    /// <summary>
    /// When this dependency was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }
}
