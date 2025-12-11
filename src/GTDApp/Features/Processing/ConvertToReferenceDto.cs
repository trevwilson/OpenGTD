namespace GTDApp.Features.Processing;

/// <summary>
/// Data needed to convert an inbox item to reference material.
/// </summary>
public class ConvertToReferenceDto
{
    public int InboxItemId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? FilePath { get; set; }
    public List<string> Tags { get; set; } = new();
}
