using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using OpenGTD.Features.Attachments;
using OpenGTD.Features.Contexts;
using OpenGTD.Features.Projects;
using OpenGTD.Shared;

namespace OpenGTD.Features.Inbox;

/// <summary>
/// An item captured to the inbox that needs to be processed.
/// In GTD, everything goes to the inbox first before being organized.
/// </summary>
public class InboxItem : BaseEntity
{
    [Required]
    [StringLength(500)]
    public string Title { get; set; } = string.Empty;

    [StringLength(4000)]
    public string? Description { get; set; }

    /// <summary>
    /// Type of inbox item based on its source.
    /// </summary>
    [Required]
    public InboxItemType Type { get; set; } = InboxItemType.Note;

    /// <summary>
    /// When the item was originally captured.
    /// </summary>
    [Required]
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

    #region Parsed Suggestions

    /// <summary>
    /// Original input before metadata extraction, for debugging/audit.
    /// </summary>
    public string? RawTitle { get; set; }

    /// <summary>
    /// Suggested context extracted from inline syntax (e.g., @phone).
    /// </summary>
    public Guid? SuggestedContextId { get; set; }

    /// <summary>
    /// Suggested project extracted from inline syntax (e.g., +finance).
    /// </summary>
    public Guid? SuggestedProjectId { get; set; }

    /// <summary>
    /// Name of project to create during processing (from +new:name syntax).
    /// </summary>
    public string? PendingProjectName { get; set; }

    /// <summary>
    /// Suggested priority extracted from inline syntax (e.g., !high).
    /// </summary>
    public Priority? SuggestedPriority { get; set; }

    /// <summary>
    /// Suggested time estimate in minutes extracted from inline syntax (e.g., 5min).
    /// </summary>
    public int? SuggestedTimeMinutes { get; set; }

    /// <summary>
    /// Suggested due date extracted from inline syntax (e.g., due:friday).
    /// </summary>
    public DateOnly? SuggestedDueDate { get; set; }

    /// <summary>
    /// Suggested processing destination extracted from inline syntax (e.g., ~someday).
    /// </summary>
    public ProcessingDestination? SuggestedDestination { get; set; }

    #endregion

    #region Computed Properties (not persisted)

    /// <summary>
    /// Name of suggested context. Populated from SuggestedContext navigation.
    /// </summary>
    [NotMapped]
    public string? SuggestedContextName { get; set; }

    /// <summary>
    /// Title of suggested project. Populated from SuggestedProject navigation.
    /// </summary>
    [NotMapped]
    public string? SuggestedProjectTitle { get; set; }

    /// <summary>
    /// Count of attachments. Computed from Attachments collection.
    /// </summary>
    [Required]
    [NotMapped]
    public int AttachmentCount { get; set; }

    #endregion

    #region Navigation Properties

    [JsonIgnore]
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();

    /// <summary>
    /// Navigation property for suggested context.
    /// </summary>
    [JsonIgnore]
    public Context? SuggestedContext { get; set; }

    /// <summary>
    /// Navigation property for suggested project.
    /// </summary>
    [JsonIgnore]
    public Project? SuggestedProject { get; set; }

    #endregion
}
