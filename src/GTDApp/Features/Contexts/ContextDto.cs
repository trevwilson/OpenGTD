namespace GTDApp.Features.Contexts;

public class ContextDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Icon { get; set; }
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }
    public int ActiveActionCount { get; set; }
}
