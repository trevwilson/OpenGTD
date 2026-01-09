namespace GTDApp.Features.SomedayMaybe;

/// <summary>
/// Data Transfer Object for Someday/Maybe items.
/// </summary>
public class SomedayMaybeItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Category { get; set; }
    public DateTime? ReviewDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ModifiedAt { get; set; }
}
