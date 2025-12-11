using GTDApp.Shared;

namespace GTDApp.Features.Reference;

/// <summary>
/// A tag for categorizing reference materials.
/// </summary>
public class Tag : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    // Navigation properties
    public ICollection<ReferenceTag> ReferenceTags { get; set; } = new List<ReferenceTag>();
}
