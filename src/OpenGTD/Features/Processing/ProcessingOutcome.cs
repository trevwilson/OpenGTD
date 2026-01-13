namespace OpenGTD.Features.Processing;

/// <summary>
/// Outcome of processing an inbox item through the GTD workflow.
/// </summary>
public enum ProcessingOutcome
{
    /// <summary>
    /// No outcome (default for failed operations).
    /// </summary>
    None = 0,

    /// <summary>
    /// Item was converted to an action item (task).
    /// </summary>
    ConvertedToAction = 1,

    /// <summary>
    /// Item was converted to a project (with initial action).
    /// </summary>
    ConvertedToProject = 2,

    /// <summary>
    /// Item was moved to Someday/Maybe list.
    /// </summary>
    SomedayMaybe = 3,

    /// <summary>
    /// Item was saved as reference material.
    /// </summary>
    Reference = 4,

    /// <summary>
    /// Item was deleted/trashed.
    /// </summary>
    Deleted = 5,

    /// <summary>
    /// Item was delegated (future: tracking waiting-for).
    /// </summary>
    Delegated = 6
}
