namespace GTDApp.Features.Reference;

/// <summary>
/// Data Transfer Object for creating or updating a Reference item.
/// </summary>
public class UpdateReferenceItemDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>
    /// URL or path to the reference material.
    /// </summary>
    public string? Url { get; set; }

    /// <summary>
    /// Tag names to associate with this reference.
    /// New tags will be created automatically.
    /// </summary>
    public List<string> Tags { get; set; } = new();
}
