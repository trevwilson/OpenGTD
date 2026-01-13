using System.Text.Json.Serialization;

namespace OpenGTD.Features.Reference;

/// <summary>
/// Many-to-many relationship between ReferenceItem and Tag.
/// </summary>
public class ReferenceTag
{
    /// <summary>
    /// Unique identifier for this tag assignment.
    /// </summary>
    public Guid Id { get; set; }

    public Guid ReferenceItemId { get; set; }

    [JsonIgnore]
    public ReferenceItem ReferenceItem { get; set; } = null!;

    public Guid TagId { get; set; }

    [JsonIgnore]
    public Tag Tag { get; set; } = null!;
}
