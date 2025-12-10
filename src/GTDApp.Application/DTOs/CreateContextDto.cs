namespace GTDApp.Application.DTOs;

/// <summary>
/// Data Transfer Object for creating a new context.
/// </summary>
public class CreateContextDto
{
    public string Name { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? Description { get; set; }
    public string? Icon { get; set; }
    public bool IsActive { get; set; } = true;
    public int? SortOrder { get; set; }
}

