using GTDApp.Domain.Enums;

namespace GTDApp.Application.DTOs;

public class CreateProjectDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? DesiredOutcome { get; set; }
    public Priority Priority { get; set; } = Priority.Normal;
    public DateTime? StartDate { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? Deadline { get; set; }
    public string? InitialActionTitle { get; set; }
}
