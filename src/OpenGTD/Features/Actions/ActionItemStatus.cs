namespace OpenGTD.Features.Actions;

/// <summary>
/// Status of an action item (task).
/// </summary>
public enum ActionItemStatus
{
    /// <summary>
    /// Task is active and available to work on.
    /// </summary>
    Active = 0,

    /// <summary>
    /// Task is waiting for external input, dependency, or delegated response.
    /// </summary>
    Waiting = 1,

    /// <summary>
    /// Task has been completed.
    /// </summary>
    Completed = 2,

    /// <summary>
    /// Task has been cancelled/abandoned.
    /// </summary>
    Cancelled = 3
}
