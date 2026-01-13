using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using OpenGTD.Features.Actions;
using OpenGTD.Features.Inbox;
using OpenGTD.Features.Projects;
using OpenGTD.Features.Reference;
using OpenGTD.Features.SomedayMaybe;
using OpenGTD.Shared;

namespace OpenGTD.Features.Attachments;

/// <summary>
/// A file or link reference attached to a task, project, or inbox item.
/// By default, stores references (paths/URLs) rather than file content.
/// </summary>
public class Attachment : BaseEntity
{
    /// <summary>
    /// Display name for the attachment.
    /// </summary>
    [MaxLength(500)]
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Full path (for files) or URL (for links).
    /// </summary>
    [MaxLength(2000)]
    public string FilePath { get; set; } = string.Empty;

    /// <summary>
    /// Type of attachment.
    /// </summary>
    public AttachmentType Type { get; set; }

    /// <summary>
    /// MIME type if known (e.g., "application/pdf").
    /// </summary>
    [MaxLength(200)]
    public string? MimeType { get; set; }

    /// <summary>
    /// File size in bytes if known.
    /// </summary>
    public long? FileSize { get; set; }

    /// <summary>
    /// Optional notes about this attachment.
    /// </summary>
    [MaxLength(2000)]
    public string? Notes { get; set; }

    /// <summary>
    /// External system identifier (e.g., for email attachments).
    /// </summary>
    [MaxLength(500)]
    public string? ExternalId { get; set; }

    #region Polymorphic Relationships

    // An attachment belongs to exactly one of these entities

    public Guid? ActionItemId { get; set; }

    [JsonIgnore]
    public ActionItem? ActionItem { get; set; }

    public Guid? ProjectId { get; set; }

    [JsonIgnore]
    public Project? Project { get; set; }

    public Guid? InboxItemId { get; set; }

    [JsonIgnore]
    public InboxItem? InboxItem { get; set; }

    public Guid? ReferenceItemId { get; set; }

    [JsonIgnore]
    public ReferenceItem? ReferenceItem { get; set; }

    public Guid? SomedayMaybeItemId { get; set; }

    [JsonIgnore]
    public SomedayMaybeItem? SomedayMaybeItem { get; set; }

    #endregion
}
