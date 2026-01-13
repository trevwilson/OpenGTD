using OpenGTD.Features.Projects;
using OpenGTD.Shared;

namespace OpenGTD.Features.WeeklyReview;

/// <summary>
/// Data Transfer Object for project review information in weekly review.
/// </summary>
public class ProjectReviewItemDto
{
    // All properties from ProjectDto
    public Guid Id { get; set; }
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

    // Computed properties
    public int ActionItemCount { get; set; }
    public int CompletedActionItemCount { get; set; }
    public int NextActionCount { get; set; }

    // Review-specific properties
    public bool HasNextAction { get; set; }
    public bool IsApproachingDeadline { get; set; }
    public bool IsOverdue { get; set; }
    public bool HasAllTasksCompleted { get; set; }
    public bool HasOnlyWaitingTasks { get; set; }
    public string? ReviewNote { get; set; }
}
