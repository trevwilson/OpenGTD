using GTDApp.Features.Actions.Dependencies;
using GTDApp.Features.Attachments;
using GTDApp.Features.Contexts;
using GTDApp.Features.Inbox;
using GTDApp.Features.Projects;
using GTDApp.Shared;

namespace GTDApp.Features.Actions;

/// <summary>
/// An actionable task in the GTD system.
/// Named "ActionItem" to avoid conflict with System.Threading.Task.
/// </summary>
public class ActionItem : BaseEntity
{
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public ActionItemStatus Status { get; set; } = ActionItemStatus.Active;

    public Priority Priority { get; set; } = Priority.Normal;

    #region GTD-Specific Fields

    /// <summary>
    /// Whether this is marked as the next action for its project.
    /// In GTD, every active project should have at least one next action.
    /// </summary>
    public bool IsNextAction { get; set; }

    /// <summary>
    /// Energy level required to complete this task.
    /// Useful for filtering: "I'm tired, show me low-energy tasks."
    /// </summary>
    public EnergyLevel? EnergyLevel { get; set; }

    /// <summary>
    /// Estimated time to complete in minutes.
    /// Useful for filtering: "I have 15 minutes, what can I do?"
    /// </summary>
    public int? EstimatedMinutes { get; set; }

    #endregion

    #region Scheduling

    /// <summary>
    /// Date when this task becomes available to work on.
    /// Task won't appear in Next Actions list until this date.
    /// </summary>
    public DateTime? StartDate { get; set; }

    /// <summary>
    /// Target completion date (soft deadline, informational).
    /// </summary>
    public DateTime? DueDate { get; set; }

    /// <summary>
    /// Hard deadline - task must be completed by this date.
    /// </summary>
    public DateTime? Deadline { get; set; }

    public DateTime? CompletedAt { get; set; }

    #endregion

    #region Relationships

    /// <summary>
    /// The context in which this task can be performed.
    /// </summary>
    public int? ContextId { get; set; }
    public Context? Context { get; set; }

    /// <summary>
    /// The project this task belongs to (if any).
    /// </summary>
    public int? ProjectId { get; set; }
    public Project? Project { get; set; }

    /// <summary>
    /// Reference to the original inbox item this was created from.
    /// </summary>
    public int? SourceInboxItemId { get; set; }
    public InboxItem? SourceInboxItem { get; set; }

    /// <summary>
    /// Tasks that must be completed before this one can be worked on.
    /// </summary>
    public ICollection<TaskDependency> Prerequisites { get; set; } = new List<TaskDependency>();

    /// <summary>
    /// Tasks that depend on this one being completed.
    /// </summary>
    public ICollection<TaskDependency> Dependents { get; set; } = new List<TaskDependency>();

    /// <summary>
    /// File/link attachments associated with this task.
    /// </summary>
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();

    #endregion

    #region Waiting For (Future Enhancement)

    /// <summary>
    /// If status is Waiting, who/what are we waiting for?
    /// </summary>
    public string? WaitingFor { get; set; }

    /// <summary>
    /// Date when we started waiting.
    /// </summary>
    public DateTime? WaitingStartedAt { get; set; }

    #endregion
}
