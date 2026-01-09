using GTDApp.Features.Actions;
using GTDApp.Features.Inbox;
using GTDApp.Features.Projects;
using GTDApp.Features.Reference;
using GTDApp.Features.SomedayMaybe;
using GTDApp.Shared;

namespace GTDApp.Features.Attachments;

/// <summary>
/// A file or link reference attached to a task, project, or inbox item.
/// By default, stores references (paths/URLs) rather than file content.
/// </summary>
public class Attachment : BaseEntity
{
    /// <summary>
    /// Display name for the attachment.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Full path (for files) or URL (for links).
    /// </summary>
    public string FilePath { get; set; } = string.Empty;

    /// <summary>
    /// Type of attachment.
    /// </summary>
    public AttachmentType Type { get; set; }

    /// <summary>
    /// MIME type if known (e.g., "application/pdf").
    /// </summary>
    public string? MimeType { get; set; }

    /// <summary>
    /// File size in bytes if known.
    /// </summary>
    public long? FileSize { get; set; }

    /// <summary>
    /// Optional notes about this attachment.
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// External system identifier (e.g., for email attachments).
    /// </summary>
    public string? ExternalId { get; set; }

    #region Polymorphic Relationships

    // An attachment belongs to exactly one of these entities

    public Guid? ActionItemId { get; set; }
    public ActionItem? ActionItem { get; set; }

    public Guid? ProjectId { get; set; }
    public Project? Project { get; set; }

    public Guid? InboxItemId { get; set; }
    public InboxItem? InboxItem { get; set; }

    public Guid? ReferenceItemId { get; set; }
    public ReferenceItem? ReferenceItem { get; set; }

    public Guid? SomedayMaybeItemId { get; set; }
    public SomedayMaybeItem? SomedayMaybeItem { get; set; }

    #endregion
}
