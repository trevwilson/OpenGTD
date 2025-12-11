using GTDApp.Features.Attachments;
using GTDApp.Features.Processing;
using GTDApp.Shared;

namespace GTDApp.Features.Inbox;

/// <summary>
/// An item captured to the inbox that needs to be processed.
/// In GTD, everything goes to the inbox first before being organized.
/// </summary>
public class InboxItem : BaseEntity
{
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>
    /// Type of inbox item based on its source.
    /// </summary>
    public InboxItemType Type { get; set; } = InboxItemType.Note;

    /// <summary>
    /// When the item was originally captured.
    /// </summary>
    public DateTime CapturedAt { get; set; }

    #region Source Reference

    /// <summary>
    /// Path to source file or URL (for FileReference and Link types).
    /// </summary>
    public string? SourcePath { get; set; }

    /// <summary>
    /// External system identifier (e.g., email Message-ID for future IMAP integration).
    /// </summary>
    public string? ExternalId { get; set; }

    /// <summary>
    /// External system source (e.g., "IMAP:account@email.com").
    /// </summary>
    public string? ExternalSource { get; set; }

    #endregion

    #region Processing

    /// <summary>
    /// Whether this item has been processed through the GTD workflow.
    /// </summary>
    public bool IsProcessed { get; set; }

    /// <summary>
    /// What happened when this item was processed.
    /// </summary>
    public ProcessingOutcome? ProcessingOutcome { get; set; }

    /// <summary>
    /// When the item was processed.
    /// </summary>
    public DateTime? ProcessedAt { get; set; }

    /// <summary>
    /// If converted to an action, reference to the resulting action item.
    /// </summary>
    public int? ResultingActionItemId { get; set; }

    /// <summary>
    /// If converted to a project, reference to the resulting project.
    /// </summary>
    public int? ResultingProjectId { get; set; }

    #endregion

    // Navigation properties
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
}
