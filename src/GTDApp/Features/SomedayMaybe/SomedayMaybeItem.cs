using System.Text.Json.Serialization;
using GTDApp.Features.Attachments;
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
    /// Source tracking metadata copied from the inbox item.
    /// Preserved even if the original inbox item is cleaned up.
    /// </summary>
    [JsonIgnore]
    public SourceMetadata Source { get; set; } = new();

    /// <summary>
    /// Optional date to review this item.
    /// </summary>
    public DateTime? ReviewDate { get; set; }

    /// <summary>
    /// Category for organizing someday/maybe items.
    /// </summary>
    public string? Category { get; set; }

    /// <summary>
    /// File attachments associated with this item.
    /// </summary>
    [JsonIgnore]
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
}
