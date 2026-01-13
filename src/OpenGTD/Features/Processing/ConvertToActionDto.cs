using System.ComponentModel.DataAnnotations;
using OpenGTD.Features.Actions;
using OpenGTD.Shared;

namespace OpenGTD.Features.Processing;

/// <summary>
/// Data needed to convert an inbox item to an action item.
/// </summary>
public class ConvertToActionDto
{
    public Guid InboxItemId { get; set; }

    [Required]
    [StringLength(500)]
    public string Title { get; set; } = string.Empty;

    [StringLength(4000)]
    public string? Description { get; set; }

    public Guid? ContextId { get; set; }
    public Guid? ProjectId { get; set; }
    public bool IsNextAction { get; set; } = true;
    public Priority Priority { get; set; } = Priority.None;
    public EnergyLevel? EnergyLevel { get; set; }

    [Range(1, 10080)]
    public int? EstimatedMinutes { get; set; }

    public DateTime? StartDate { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? Deadline { get; set; }
}
