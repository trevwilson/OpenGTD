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
}
