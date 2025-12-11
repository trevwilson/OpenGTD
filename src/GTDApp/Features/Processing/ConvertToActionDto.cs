using GTDApp.Features.Actions;
using GTDApp.Shared;

namespace GTDApp.Features.Processing;

/// <summary>
/// Data needed to convert an inbox item to an action item.
/// </summary>
public class ConvertToActionDto
{
    public int InboxItemId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? ContextId { get; set; }
    public int? ProjectId { get; set; }
    public bool IsNextAction { get; set; } = true;
    public Priority Priority { get; set; } = Priority.Normal;
    public EnergyLevel? EnergyLevel { get; set; }
    public int? EstimatedMinutes { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? Deadline { get; set; }
}
