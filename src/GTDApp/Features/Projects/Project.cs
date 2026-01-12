using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using GTDApp.Features.Actions;
using GTDApp.Features.Attachments;
using GTDApp.Shared;

namespace GTDApp.Features.Projects;

/// <summary>
/// GTD Project - any desired outcome requiring more than one action step.
/// </summary>
public class Project : BaseEntity
{
    [Required]
    [StringLength(500)]
    public string Title { get; set; } = string.Empty;

    [StringLength(4000)]
    public string? Description { get; set; }

    /// <summary>
    /// GTD concept: What does "done" look like for this project?
    /// </summary>
    [StringLength(2000)]
    public string? DesiredOutcome { get; set; }

    [Required]
    public ProjectStatus Status { get; set; } = ProjectStatus.Active;

    [Required]
    public Priority Priority { get; set; } = Priority.None;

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
    [JsonIgnore]
    public SourceMetadata Source { get; set; } = new();

    /// <summary>
    /// Used on create to optionally create an initial action for the project.
    /// Not persisted to database.
    /// </summary>
    [NotMapped]
    public string? InitialActionTitle { get; set; }

    // Navigation properties
    [JsonIgnore]
    public ICollection<ActionItem> ActionItems { get; set; } = new List<ActionItem>();

    [JsonIgnore]
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();

    #region Computed Properties (not persisted, require ActionItems to be loaded)

    /// <summary>
    /// Count of all action items in this project.
    /// </summary>
    [Required]
    [NotMapped]
    public int ActionItemCount => ActionItems?.Count ?? 0;

    /// <summary>
    /// Count of completed action items.
    /// </summary>
    [Required]
    [NotMapped]
    public int CompletedActionItemCount => ActionItems?.Count(a => a.Status == ActionItemStatus.Completed) ?? 0;

    /// <summary>
    /// Count of active action items marked as next action.
    /// </summary>
    [Required]
    [NotMapped]
    public int NextActionCount => ActionItems?.Count(a => a.IsNextAction && a.Status == ActionItemStatus.Active) ?? 0;

    /// <summary>
    /// Count of active action items.
    /// </summary>
    [Required]
    [NotMapped]
    public int ActiveActionCount => ActionItems?.Count(a => a.Status == ActionItemStatus.Active) ?? 0;

    /// <summary>
    /// Count of waiting action items.
    /// </summary>
    [Required]
    [NotMapped]
    public int WaitingActionCount => ActionItems?.Count(a => a.Status == ActionItemStatus.Waiting) ?? 0;

    /// <summary>
    /// No designated next action - user should create or designate one.
    /// True for empty projects too (they need a next action created).
    /// </summary>
    [Required]
    [NotMapped]
    public bool HasNoNextActions => NextActionCount == 0;

    /// <summary>
    /// Has actions but all are done (Completed/Cancelled) - user should evaluate if project is complete or add more work.
    /// </summary>
    [Required]
    [NotMapped]
    public bool HasNoIncompleteActions => ActionItemCount > 0
        && (ActionItems?.All(a => a.Status is ActionItemStatus.Completed or ActionItemStatus.Cancelled) ?? true);

    /// <summary>
    /// All incomplete actions are Waiting - user should check if any are now unblocked.
    /// </summary>
    [Required]
    [NotMapped]
    public bool HasOnlyWaitingActions
    {
        get
        {
            var incomplete = ActionItems?.Where(a => a.Status is not ActionItemStatus.Completed and not ActionItemStatus.Cancelled).ToList();
            return incomplete?.Count > 0 && incomplete.All(a => a.Status == ActionItemStatus.Waiting);
        }
    }

    #endregion
}
