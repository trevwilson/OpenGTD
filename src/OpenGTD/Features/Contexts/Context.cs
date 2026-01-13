using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using OpenGTD.Features.Actions;
using OpenGTD.Shared;

namespace OpenGTD.Features.Contexts;

/// <summary>
/// GTD Context representing where/how a task can be performed.
/// Examples: @computer, @phone, @errands, @home, @office
/// </summary>
public class Context : BaseEntity
{
    /// <summary>
    /// Internal name (e.g., "computer").
    /// </summary>
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Display name with @ prefix (e.g., "@computer").
    /// </summary>
    [Required]
    [StringLength(100)]
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Optional description of when to use this context.
    /// </summary>
    [StringLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// Icon identifier (emoji or CSS class).
    /// </summary>
    [StringLength(50)]
    public string? Icon { get; set; }

    /// <summary>
    /// Order for display in lists. Null on input means auto-calculate.
    /// </summary>
    public int? SortOrder { get; set; }

    /// <summary>
    /// Whether this context is currently active/visible.
    /// </summary>
    [Required]
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Count of active (non-completed) actions using this context.
    /// Computed at query time, not persisted.
    /// </summary>
    [Required]
    [NotMapped]
    public int ActiveActionCount { get; set; }

    // Navigation properties
    [JsonIgnore]
    public ICollection<ActionItem> ActionItems { get; set; } = new List<ActionItem>();
}
