using GTDApp.Features.Actions;
using GTDApp.Shared;

namespace GTDApp.Features.SomedayMaybe;

/// <summary>
/// Data Transfer Object for converting a someday/maybe item to an action item.
/// </summary>
public class ConvertSomedayMaybeToActionDto
{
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
