namespace OpenGTD.Features.Attachments;

public interface IAttachmentService
{
    /// <summary>
    /// Gets all attachments (for sync purposes).
    /// </summary>
    Task<List<Attachment>> GetAllAsync();

    /// <summary>
    /// Creates an attachment record in the database.
    /// </summary>
    Task<AttachmentDto> CreateAsync(CreateAttachmentDto dto);

    /// <summary>
    /// Gets attachments for a specific inbox item.
    /// </summary>
    Task<List<AttachmentDto>> GetByInboxItemIdAsync(Guid inboxItemId);

    /// <summary>
    /// Gets attachments for a specific action item.
    /// </summary>
    Task<List<AttachmentDto>> GetByActionItemIdAsync(Guid actionItemId);

    /// <summary>
    /// Gets attachments for a specific project.
    /// </summary>
    Task<List<AttachmentDto>> GetByProjectIdAsync(Guid projectId);

    /// <summary>
    /// Gets attachments for a specific reference item.
    /// </summary>
    Task<List<AttachmentDto>> GetByReferenceItemIdAsync(Guid referenceItemId);

    /// <summary>
    /// Gets attachments for a specific someday/maybe item.
    /// </summary>
    Task<List<AttachmentDto>> GetBySomedayMaybeItemIdAsync(Guid somedayMaybeItemId);

    /// <summary>
    /// Gets an attachment by ID.
    /// </summary>
    Task<AttachmentDto?> GetByIdAsync(Guid id);

    /// <summary>
    /// Deletes an attachment and its associated file.
    /// </summary>
    Task DeleteAsync(Guid id);

    /// <summary>
    /// Updates the file path for an attachment after offline sync upload.
    /// </summary>
    Task UpdateFilePathAsync(Guid id, string filePath);

    /// <summary>
    /// Creates an attachment from PowerSync sync (metadata only, no file).
    /// </summary>
    Task<AttachmentDto> CreateFromSyncAsync(CreateAttachmentFromSyncDto dto);

    /// <summary>
    /// Updates an attachment from PowerSync sync.
    /// </summary>
    Task UpdateFromSyncAsync(Guid id, UpdateAttachmentFromSyncDto dto);
}

/// <summary>
/// Data Transfer Object for attachment information returned from the API.
/// </summary>
public class AttachmentDto
{
    /// <summary>Unique identifier for the attachment.</summary>
    public Guid Id { get; set; }

    /// <summary>Original filename of the attachment.</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>Storage path or URL for the file.</summary>
    public string FilePath { get; set; } = string.Empty;

    /// <summary>Attachment type as a string (File, Link, Image, etc.).</summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>MIME type of the file (e.g., "image/png", "application/pdf").</summary>
    public string? MimeType { get; set; }

    /// <summary>File size in bytes.</summary>
    public long? FileSize { get; set; }

    /// <summary>Optional notes or description for the attachment.</summary>
    public string? Notes { get; set; }

    /// <summary>When the attachment was created.</summary>
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Data Transfer Object for creating a new attachment.
/// </summary>
public class CreateAttachmentDto
{
    /// <summary>Original filename of the attachment.</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>Storage path or URL for the file.</summary>
    public string FilePath { get; set; } = string.Empty;

    /// <summary>Type of attachment (File, Link, Image, etc.).</summary>
    public AttachmentType Type { get; set; } = AttachmentType.File;

    /// <summary>MIME type of the file.</summary>
    public string? MimeType { get; set; }

    /// <summary>File size in bytes.</summary>
    public long? FileSize { get; set; }

    /// <summary>Optional notes or description.</summary>
    public string? Notes { get; set; }

    // One of these must be set

    /// <summary>Parent inbox item ID (if attaching to an inbox item).</summary>
    public Guid? InboxItemId { get; set; }

    /// <summary>Parent action item ID (if attaching to an action).</summary>
    public Guid? ActionItemId { get; set; }

    /// <summary>Parent project ID (if attaching to a project).</summary>
    public Guid? ProjectId { get; set; }

    /// <summary>Parent reference item ID (if attaching to reference material).</summary>
    public Guid? ReferenceItemId { get; set; }

    /// <summary>Parent someday/maybe item ID (if attaching to a someday/maybe item).</summary>
    public Guid? SomedayMaybeItemId { get; set; }
}

/// <summary>
/// DTO for creating attachment from PowerSync sync (includes client-generated ID).
/// </summary>
public class CreateAttachmentFromSyncDto
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public int Type { get; set; }
    public string? MimeType { get; set; }
    public long? FileSize { get; set; }
    public string? Notes { get; set; }
    public Guid? InboxItemId { get; set; }
    public Guid? ActionItemId { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid? ReferenceItemId { get; set; }
    public Guid? SomedayMaybeItemId { get; set; }
    public DateTime? CreatedAt { get; set; }
}

/// <summary>
/// DTO for updating attachment from PowerSync sync.
/// </summary>
public class UpdateAttachmentFromSyncDto
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public int Type { get; set; }
    public string? MimeType { get; set; }
    public long? FileSize { get; set; }
    public string? Notes { get; set; }
    public Guid? InboxItemId { get; set; }
    public Guid? ActionItemId { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid? ReferenceItemId { get; set; }
    public Guid? SomedayMaybeItemId { get; set; }
}
