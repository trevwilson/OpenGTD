using GTDApp.Shared;

namespace GTDApp.Features.Inbox;

public class InboxItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Type { get; set; } = string.Empty;
    public DateTime CapturedAt { get; set; }
    public string? SourcePath { get; set; }

    // Parsed suggestions
    public string? RawTitle { get; set; }
    public Guid? SuggestedContextId { get; set; }
    public string? SuggestedContextName { get; set; }
    public Guid? SuggestedProjectId { get; set; }
    public string? SuggestedProjectTitle { get; set; }
    public string? PendingProjectName { get; set; }
    public Priority? SuggestedPriority { get; set; }
    public int? SuggestedTimeMinutes { get; set; }
    public DateOnly? SuggestedDueDate { get; set; }
    public ProcessingDestination? SuggestedDestination { get; set; }
    public int AttachmentCount { get; set; }
}
