namespace OpenGTD.Features.Processing;

/// <summary>
/// Data needed to convert an inbox item to a someday/maybe item.
/// </summary>
public class ConvertToSomedayMaybeDto
{
    public Guid InboxItemId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Category { get; set; }
    public DateTime? ReviewDate { get; set; }
}
