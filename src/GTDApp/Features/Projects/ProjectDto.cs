using GTDApp.Shared;

namespace GTDApp.Features.Projects;

public class ProjectDto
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

    // Computed counts
    public int ActionItemCount { get; set; }
    public int CompletedActionItemCount { get; set; }
    public int NextActionCount { get; set; }
    public int ActiveActionCount { get; set; }
    public int WaitingActionCount { get; set; }

    // Computed state indicators for UI

    /// <summary>
    /// No designated next action - user should create or designate one.
    /// True for empty projects too (they need a next action created).
    /// </summary>
    public bool HasNoNextActions => NextActionCount == 0;

    /// <summary>
    /// Has actions but all are done (Completed/Cancelled) - user should evaluate if project is complete or add more work.
    /// </summary>
    public bool HasNoIncompleteActions => ActionItemCount > 0
        && ActiveActionCount == 0
        && WaitingActionCount == 0;

    /// <summary>
    /// All incomplete actions are Waiting - user should check if any are now unblocked.
    /// </summary>
    public bool HasOnlyWaitingActions => WaitingActionCount > 0
        && WaitingActionCount == ActionItemCount - CompletedActionItemCount;
}
