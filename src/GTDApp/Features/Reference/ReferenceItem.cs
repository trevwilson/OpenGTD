using GTDApp.Features.Attachments;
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
    /// Source tracking metadata copied from the inbox item.
    /// Preserved even if the original inbox item is cleaned up.
    /// </summary>
    public SourceMetadata Source { get; set; } = new();

    // Navigation properties
    public ICollection<ReferenceTag> ReferenceTags { get; set; } = new List<ReferenceTag>();
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
}
