namespace GTDApp.Application.DTOs;

/// <summary>
/// Data Transfer Object for updating an existing context.
/// </summary>
public class UpdateContextDto
{
    public string Name { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? Description { get; set; }
    public string? Icon { get; set; }
    public bool IsActive { get; set; }
    public int? SortOrder { get; set; }
}

