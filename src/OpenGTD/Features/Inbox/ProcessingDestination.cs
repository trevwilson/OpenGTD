namespace OpenGTD.Features.Inbox;

/// <summary>
/// Suggested or selected destination when processing an inbox item.
/// </summary>
public enum ProcessingDestination
{
    /// <summary>
    /// Convert to a next action or scheduled action.
    /// </summary>
    Action = 1,

    /// <summary>
    /// Create a new project (multi-step outcome).
    /// </summary>
    Project = 2,

    /// <summary>
    /// Delegate to someone else.
    /// </summary>
    Delegate = 3,

    /// <summary>
    /// File as reference material.
    /// </summary>
    Reference = 4,

    /// <summary>
    /// Move to someday/maybe list.
    /// </summary>
    SomedayMaybe = 5,

    /// <summary>
    /// Delete/trash the item.
    /// </summary>
    Trash = 6
}
