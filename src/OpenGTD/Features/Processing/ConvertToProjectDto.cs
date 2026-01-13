using System.ComponentModel.DataAnnotations;
using OpenGTD.Features.Actions;
using OpenGTD.Shared;

namespace OpenGTD.Features.Processing;

/// <summary>
/// Data needed to convert an inbox item to a project with an initial action.
/// </summary>
public class ConvertToProjectDto
{
    public Guid InboxItemId { get; set; }

    // Project details
    [Required]
    [StringLength(500)]
    public string ProjectTitle { get; set; } = string.Empty;

    [StringLength(4000)]
    public string? ProjectDescription { get; set; }

    [StringLength(2000)]
    public string? DesiredOutcome { get; set; }

    public Priority ProjectPriority { get; set; } = Priority.None;
    public DateTime? ProjectDueDate { get; set; }
    public DateTime? ProjectDeadline { get; set; }

    // Initial next action (optional but recommended per GTD)
    [StringLength(500)]
    public string? InitialActionTitle { get; set; }

    public Guid? InitialActionContextId { get; set; }
    public EnergyLevel? InitialActionEnergyLevel { get; set; }

    [Range(1, 10080)]
    public int? InitialActionEstimatedMinutes { get; set; }

    public Priority? InitialActionPriority { get; set; }
    public DateTime? InitialActionDueDate { get; set; }
}
