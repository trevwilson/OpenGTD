namespace GTDApp.Features.Reference;

/// <summary>
/// Data Transfer Object for Tags.
/// </summary>
public class TagDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>
    /// Number of reference items using this tag.
    /// </summary>
    public int ReferenceCount { get; set; }
}
