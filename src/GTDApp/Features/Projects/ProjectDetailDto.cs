using GTDApp.Features.Actions;
using GTDApp.Shared;

namespace GTDApp.Features.Projects;

public class ProjectDetailDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? DesiredOutcome { get; set; }
    public ProjectStatus Status { get; set; }
    public Priority Priority { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? Deadline { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    // Related data
    public List<ActionItemDto> ActionItems { get; set; } = new();
    public List<ActionItemDto> NextActions { get; set; } = new();

    // Computed state properties for UI indicators and Weekly Review

    /// <summary>
    /// Has actions but none are Active - user should designate a next action.
    /// </summary>
    public bool HasNoNextActions => ActionItems.Count > 0
        && !ActionItems.Any(a => a.Status == ActionItemStatus.Active);

    /// <summary>
    /// Empty or all done (Completed/Cancelled) - user should evaluate if project is complete.
    /// </summary>
    public bool HasNoIncompleteActions => ActionItems.Count == 0
        || ActionItems.All(a => a.Status is ActionItemStatus.Completed or ActionItemStatus.Cancelled);

    /// <summary>
    /// All actions are Waiting - user should check if any are now unblocked.
    /// </summary>
    public bool HasOnlyWaitingActions => ActionItems.Count > 0
        && ActionItems.All(a => a.Status == ActionItemStatus.Waiting);
}
