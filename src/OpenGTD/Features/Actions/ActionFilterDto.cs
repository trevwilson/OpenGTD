using OpenGTD.Shared;

namespace OpenGTD.Features.Actions;

/// <summary>
/// Filter criteria for querying action items.
/// </summary>
public class ActionFilterDto
{
    /// <summary>Filter by context (e.g., @home, @office, @phone).</summary>
    public Guid? ContextId { get; set; }

    /// <summary>Filter by action status (Active, Completed, etc.).</summary>
    public ActionItemStatus? Status { get; set; }

    /// <summary>Filter by priority level.</summary>
    public Priority? Priority { get; set; }

    /// <summary>Filter by energy level required.</summary>
    public EnergyLevel? EnergyLevel { get; set; }

    /// <summary>Filter by maximum estimated duration in minutes.</summary>
    public int? MaxEstimatedMinutes { get; set; }

    /// <summary>Filter to only next actions (true) or non-next actions (false).</summary>
    public bool? IsNextAction { get; set; }

    /// <summary>Filter to only items with deadlines (true) or without (false).</summary>
    public bool? HasDeadline { get; set; }

    /// <summary>Filter by parent project.</summary>
    public Guid? ProjectId { get; set; }

    /// <summary>Search text to match against title and description.</summary>
    public string? SearchText { get; set; }
}
