namespace GTDApp.Features.SomedayMaybe;

/// <summary>
/// Data Transfer Object for updating a someday/maybe item.
/// </summary>
public class UpdateSomedayMaybeDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Category { get; set; }
    public DateTime? ReviewDate { get; set; }
}
