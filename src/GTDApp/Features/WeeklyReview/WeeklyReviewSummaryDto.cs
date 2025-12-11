using GTDApp.Features.Actions;
using GTDApp.Features.SomedayMaybe;

namespace GTDApp.Features.WeeklyReview;

/// <summary>
/// Data Transfer Object for weekly review summary containing all review sections.
/// </summary>
public class WeeklyReviewSummaryDto
{
    public int UnprocessedInboxCount { get; set; }
    public List<ProjectReviewItemDto> ProjectsNeedingAttention { get; set; } = new();
    public List<SomedayMaybeItemDto> ItemsDueForReview { get; set; } = new();
    public List<ActionItemDto> OverdueActions { get; set; } = new();
    public List<ActionItemDto> BlockedActions { get; set; } = new();
    public int ActiveProjectsWithoutNextActions { get; set; }
    public DateTime? LastReviewDate { get; set; }
}
