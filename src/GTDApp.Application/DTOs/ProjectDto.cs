using GTDApp.Domain.Enums;

namespace GTDApp.Application.DTOs;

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

    // Computed properties
    public int ActionItemCount { get; set; }
    public int CompletedActionItemCount { get; set; }
    public int NextActionCount { get; set; }
}
