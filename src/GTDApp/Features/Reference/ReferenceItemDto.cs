namespace GTDApp.Features.Reference;

/// <summary>
/// Data Transfer Object for Reference items.
/// </summary>
public class ReferenceItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>
    /// File path or URL to the reference material.
    /// </summary>
    public string? FilePath { get; set; }

    /// <summary>
    /// Tags associated with this reference.
    /// </summary>
    public List<string> Tags { get; set; } = new();

    /// <summary>
    /// Source information (where this reference came from).
    /// </summary>
    public string? SourceDescription { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? ModifiedAt { get; set; }
}
