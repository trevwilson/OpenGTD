using GTDApp.Shared;

namespace GTDApp.Features.SomedayMaybe;

/// <summary>
/// A Someday/Maybe item - something not currently actionable but worth remembering.
/// In GTD, these are reviewed periodically to decide if they become actionable.
/// </summary>
public class SomedayMaybeItem : BaseEntity
{
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>
    /// Reference to the inbox item this came from (if any).
    /// </summary>
    public int? SourceInboxItemId { get; set; }

    /// <summary>
    /// Optional date to review this item.
    /// </summary>
    public DateTime? ReviewDate { get; set; }

    /// <summary>
    /// Category for organizing someday/maybe items.
    /// </summary>
    public string? Category { get; set; }
}
