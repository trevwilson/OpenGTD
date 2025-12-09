namespace GTDApp.Application.DTOs;

public class InboxItemDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Type { get; set; } = string.Empty;
    public DateTime CapturedAt { get; set; }
    public string? SourcePath { get; set; }
    public bool IsProcessed { get; set; }
}
