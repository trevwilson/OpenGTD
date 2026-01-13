using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using OpenGTD.Shared;

namespace OpenGTD.Features.Reference;

/// <summary>
/// A tag for categorizing reference materials.
/// </summary>
public class Tag : BaseEntity
{
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// Number of reference items using this tag. Computed at query time.
    /// </summary>
    [Required]
    [NotMapped]
    public int ReferenceCount { get; set; }

    // Navigation properties
    [JsonIgnore]
    public ICollection<ReferenceTag> ReferenceTags { get; set; } = new List<ReferenceTag>();
}
