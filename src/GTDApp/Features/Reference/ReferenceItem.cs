using GTDApp.Shared;

namespace GTDApp.Features.Reference;

/// <summary>
/// Non-actionable reference material stored for future lookup.
/// </summary>
public class ReferenceItem : BaseEntity
{
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>
    /// Path or URL to the reference material.
    /// </summary>
    public string? FilePath { get; set; }

    /// <summary>
    /// Reference to the inbox item this came from (if any).
    /// </summary>
    public int? SourceInboxItemId { get; set; }

    // Navigation properties
    public ICollection<ReferenceTag> ReferenceTags { get; set; } = new List<ReferenceTag>();
}
