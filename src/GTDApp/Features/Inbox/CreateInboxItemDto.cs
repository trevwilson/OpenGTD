namespace GTDApp.Features.Inbox;

/// <summary>
/// DTO for creating a new inbox item with full control over all fields.
/// </summary>
public class CreateInboxItemDto
{
    /// <summary>
    /// Title/summary of the inbox item.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Optional description or body content.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Type of inbox item.
    /// </summary>
    public InboxItemType Type { get; set; } = InboxItemType.Note;

    /// <summary>
    /// Path to source file or URL (for FileReference and Link types).
    /// </summary>
    public string? SourcePath { get; set; }

    /// <summary>
    /// External system identifier (e.g., email Message-ID).
    /// </summary>
    public string? ExternalId { get; set; }

    /// <summary>
    /// External system source (e.g., "Gmail", "Outlook").
    /// </summary>
    public string? ExternalSource { get; set; }
}
