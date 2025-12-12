using GTDApp.Features.Actions;
using GTDApp.Features.Attachments;
using GTDApp.Shared;

namespace GTDApp.Features.Projects;

/// <summary>
/// GTD Project - any desired outcome requiring more than one action step.
/// </summary>
public class Project : BaseEntity
{
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>
    /// GTD concept: What does "done" look like for this project?
    /// </summary>
    public string? DesiredOutcome { get; set; }

    public ProjectStatus Status { get; set; } = ProjectStatus.Active;

    public Priority Priority { get; set; } = Priority.Normal;

    /// <summary>
    /// When work on this project should begin.
    /// </summary>
    public DateTime? StartDate { get; set; }

    /// <summary>
    /// Target completion date (soft deadline).
    /// </summary>
    public DateTime? DueDate { get; set; }

    /// <summary>
    /// Hard deadline - must be completed by this date.
    /// </summary>
    public DateTime? Deadline { get; set; }

    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// Source tracking metadata copied from the inbox item.
    /// Preserved even if the original inbox item is cleaned up.
    /// </summary>
    public SourceMetadata Source { get; set; } = new();

    // Navigation properties
    public ICollection<ActionItem> ActionItems { get; set; } = new List<ActionItem>();
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
}
