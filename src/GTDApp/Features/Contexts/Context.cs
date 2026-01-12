using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using GTDApp.Features.Actions;
using GTDApp.Shared;

namespace GTDApp.Features.Contexts;

/// <summary>
/// GTD Context representing where/how a task can be performed.
/// Examples: @computer, @phone, @errands, @home, @office
/// </summary>
public class Context : BaseEntity
{
    /// <summary>
    /// Internal name (e.g., "computer").
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Display name with @ prefix (e.g., "@computer").
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Optional description of when to use this context.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Icon identifier (emoji or CSS class).
    /// </summary>
    public string? Icon { get; set; }

    /// <summary>
    /// Order for display in lists. Null on input means auto-calculate.
    /// </summary>
    public int? SortOrder { get; set; }

    /// <summary>
    /// Whether this context is currently active/visible.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Count of active (non-completed) actions using this context.
    /// Computed at query time, not persisted.
    /// </summary>
    [NotMapped]
    public int ActiveActionCount { get; set; }

    // Navigation properties
    [JsonIgnore]
    public ICollection<ActionItem> ActionItems { get; set; } = new List<ActionItem>();
}
