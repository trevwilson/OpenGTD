using GTDApp.Shared;

namespace GTDApp.Features.Actions;

public class ActionFilterDto
{
    public int? ContextId { get; set; }
    public ActionItemStatus? Status { get; set; }
    public Priority? Priority { get; set; }
    public EnergyLevel? EnergyLevel { get; set; }
    public int? MaxEstimatedMinutes { get; set; }
    public bool? IsNextAction { get; set; }
    public bool? HasDeadline { get; set; }
    public int? ProjectId { get; set; }
    public string? SearchText { get; set; }
}
