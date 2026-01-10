namespace GTDApp.Features.Reference;

/// <summary>
/// Data Transfer Object for creating or updating a Reference item.
/// </summary>
public class UpdateReferenceItemDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>
    /// File path or URL to the reference material.
    /// </summary>
    public string? FilePath { get; set; }

    /// <summary>
    /// Tag names to associate with this reference.
    /// New tags will be created automatically.
    /// </summary>
    public List<string> Tags { get; set; } = new();
}
