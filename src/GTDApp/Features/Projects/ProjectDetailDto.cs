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
    /// No designated next action - user should create or designate one.
    /// True for empty projects too (they need a next action created).
    /// </summary>
    public bool HasNoNextActions => NextActions.Count == 0;

    /// <summary>
    /// Has actions but all are done (Completed/Cancelled) - user should evaluate if project is complete or add more work.
    /// </summary>
    public bool HasNoIncompleteActions => ActionItems.Count > 0
        && ActionItems.All(a => a.Status is ActionItemStatus.Completed or ActionItemStatus.Cancelled);

    /// <summary>
    /// All incomplete actions are Waiting - user should check if any are now unblocked.
    /// </summary>
    public bool HasOnlyWaitingActions
    {
        get
        {
            var incomplete = ActionItems.Where(a => a.Status is not ActionItemStatus.Completed and not ActionItemStatus.Cancelled).ToList();
            return incomplete.Count > 0 && incomplete.All(a => a.Status == ActionItemStatus.Waiting);
        }
    }
}
