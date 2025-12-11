namespace GTDApp.Features.Processing;

/// <summary>
/// Outcome of processing an inbox item through the GTD workflow.
/// </summary>
public enum ProcessingOutcome
{
    /// <summary>
    /// Item was converted to an action item (task).
    /// </summary>
    ConvertedToAction = 0,

    /// <summary>
    /// Item was converted to a project (with initial action).
    /// </summary>
    ConvertedToProject = 1,

    /// <summary>
    /// Item was moved to Someday/Maybe list.
    /// </summary>
    SomedayMaybe = 2,

    /// <summary>
    /// Item was saved as reference material.
    /// </summary>
    Reference = 3,

    /// <summary>
    /// Item was deleted/trashed.
    /// </summary>
    Deleted = 4,

    /// <summary>
    /// Item was delegated (future: tracking waiting-for).
    /// </summary>
    Delegated = 5
}
