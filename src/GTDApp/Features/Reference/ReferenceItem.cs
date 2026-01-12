using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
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
    [JsonIgnore]
    public SourceMetadata Source { get; set; } = new();

    /// <summary>
    /// Tag names for input/output. Not persisted - mapped to/from ReferenceTags.
    /// </summary>
    [NotMapped]
    public List<string> Tags { get; set; } = new();

    /// <summary>
    /// Formatted source description for display. Computed from Source.
    /// </summary>
    [NotMapped]
    public string? SourceDescription { get; set; }

    // Navigation properties
    [JsonIgnore]
    public ICollection<ReferenceTag> ReferenceTags { get; set; } = new List<ReferenceTag>();

    [JsonIgnore]
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
}
