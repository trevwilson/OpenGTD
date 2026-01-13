using OpenGTD.Features.Actions;
using OpenGTD.Features.SomedayMaybe;

namespace OpenGTD.Features.WeeklyReview;

/// <summary>
/// Data Transfer Object for weekly review summary containing all review sections.
/// </summary>
public class WeeklyReviewSummaryDto
{
    public int UnprocessedInboxCount { get; set; }
    public List<ProjectReviewItemDto> ProjectsNeedingAttention { get; set; } = new();
    public List<SomedayMaybeItem> ItemsDueForReview { get; set; } = new();
    public List<ActionItem> OverdueActions { get; set; } = new();
    public List<ActionItem> BlockedActions { get; set; } = new();
    public int ActiveProjectsWithoutNextActions { get; set; }
    public DateTime? LastReviewDate { get; set; }
}
