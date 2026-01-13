namespace OpenGTD.Features.Projects;

/// <summary>
/// Status of a project.
/// </summary>
public enum ProjectStatus
{
    /// <summary>
    /// Project is actively being worked on.
    /// </summary>
    Active = 0,

    /// <summary>
    /// Project is temporarily on hold.
    /// </summary>
    OnHold = 1,

    /// <summary>
    /// Project has been completed.
    /// </summary>
    Completed = 2,

    /// <summary>
    /// Project has been cancelled.
    /// </summary>
    Cancelled = 3
}
