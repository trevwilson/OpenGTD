namespace GTDApp.Features.Reference;

/// <summary>
/// Many-to-many relationship between ReferenceItem and Tag.
/// </summary>
public class ReferenceTag
{
    public int ReferenceItemId { get; set; }
    public ReferenceItem ReferenceItem { get; set; } = null!;

    public int TagId { get; set; }
    public Tag Tag { get; set; } = null!;
}
