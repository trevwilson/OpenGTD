using GTDApp.Features.Actions;
using GTDApp.Shared;

namespace GTDApp.Features.Processing;

/// <summary>
/// Data needed to convert an inbox item to a project with an initial action.
/// </summary>
public class ConvertToProjectDto
{
    public Guid InboxItemId { get; set; }

    // Project details
    public string ProjectTitle { get; set; } = string.Empty;
    public string? ProjectDescription { get; set; }
    public string? DesiredOutcome { get; set; }
    public Priority ProjectPriority { get; set; } = Priority.None;
    public DateTime? ProjectDueDate { get; set; }
    public DateTime? ProjectDeadline { get; set; }

    // Initial next action (optional but recommended per GTD)
    public string? InitialActionTitle { get; set; }
    public Guid? InitialActionContextId { get; set; }
    public EnergyLevel? InitialActionEnergyLevel { get; set; }
    public int? InitialActionEstimatedMinutes { get; set; }
    public Priority? InitialActionPriority { get; set; }
    public DateTime? InitialActionDueDate { get; set; }
}
