using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using OpenGTD.Features.Actions.Dependencies;
using OpenGTD.Features.Attachments;
using OpenGTD.Features.Contexts;
using OpenGTD.Features.Projects;
using OpenGTD.Features.Recurrence;
using OpenGTD.Shared;

namespace OpenGTD.Features.Actions;

/// <summary>
/// An actionable task in the GTD system.
/// Named "ActionItem" to avoid conflict with System.Threading.Task.
/// </summary>
public class ActionItem : BaseEntity
{
    [Required]
    [StringLength(500)]
    public string Title { get; set; } = string.Empty;

    [StringLength(4000)]
    public string? Description { get; set; }

    [Required]
    public ActionItemStatus Status { get; set; } = ActionItemStatus.Active;

    [Required]
    public Priority Priority { get; set; } = Priority.None;

    #region GTD-Specific Fields

    /// <summary>
    /// Whether this is marked as the next action for its project.
    /// In GTD, every active project should have at least one next action.
    /// </summary>
    [Required]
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
    [Range(1, 10080)]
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
    public Guid? ContextId { get; set; }

    [JsonIgnore]
    public Context? Context { get; set; }

    /// <summary>
    /// The project this task belongs to (if any).
    /// </summary>
    public Guid? ProjectId { get; set; }

    [JsonIgnore]
    public Project? Project { get; set; }

    /// <summary>
    /// Source tracking metadata copied from the inbox item.
    /// Preserved even if the original inbox item is cleaned up.
    /// </summary>
    public SourceMetadata Source { get; set; } = new();

    /// <summary>
    /// Tasks that must be completed before this one can be worked on.
    /// </summary>
    [JsonIgnore]
    public ICollection<TaskDependency> Prerequisites { get; set; } = new List<TaskDependency>();

    /// <summary>
    /// Tasks that depend on this one being completed.
    /// </summary>
    [JsonIgnore]
    public ICollection<TaskDependency> Dependents { get; set; } = new List<TaskDependency>();

    /// <summary>
    /// File/link attachments associated with this task.
    /// </summary>
    [JsonIgnore]
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();

    /// <summary>
    /// The recurrence pattern that created this task (if any).
    /// </summary>
    public Guid? RecurrencePatternId { get; set; }

    /// <summary>
    /// Navigation property to the recurrence pattern.
    /// </summary>
    [JsonIgnore]
    public RecurrencePattern? RecurrencePattern { get; set; }

    #endregion

    #region Computed Properties (not persisted)

    /// <summary>
    /// Whether this task is blocked by incomplete prerequisites.
    /// Truly computed from loaded Prerequisites navigation property.
    /// </summary>
    [Required]
    [NotMapped]
    public bool IsBlocked => Prerequisites?.Any(p =>
        p.PrerequisiteTask?.Status != ActionItemStatus.Completed) ?? false;

    #endregion

    #region Waiting For (Future Enhancement)

    /// <summary>
    /// If status is Waiting, who/what are we waiting for?
    /// </summary>
    [StringLength(200)]
    public string? WaitingFor { get; set; }

    /// <summary>
    /// Date when we started waiting.
    /// </summary>
    public DateTime? WaitingStartedAt { get; set; }

    #endregion
}
