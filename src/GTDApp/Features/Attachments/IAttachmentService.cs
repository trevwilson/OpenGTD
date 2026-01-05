namespace GTDApp.Features.Attachments;

public interface IAttachmentService
{
    /// <summary>
    /// Creates an attachment record in the database.
    /// </summary>
    Task<AttachmentDto> CreateAsync(CreateAttachmentDto dto);

    /// <summary>
    /// Gets attachments for a specific inbox item.
    /// </summary>
    Task<List<AttachmentDto>> GetByInboxItemIdAsync(int inboxItemId);

    /// <summary>
    /// Gets attachments for a specific action item.
    /// </summary>
    Task<List<AttachmentDto>> GetByActionItemIdAsync(int actionItemId);

    /// <summary>
    /// Gets attachments for a specific project.
    /// </summary>
    Task<List<AttachmentDto>> GetByProjectIdAsync(int projectId);

    /// <summary>
    /// Gets attachments for a specific reference item.
    /// </summary>
    Task<List<AttachmentDto>> GetByReferenceItemIdAsync(int referenceItemId);

    /// <summary>
    /// Gets attachments for a specific someday/maybe item.
    /// </summary>
    Task<List<AttachmentDto>> GetBySomedayMaybeItemIdAsync(int somedayMaybeItemId);

    /// <summary>
    /// Gets an attachment by ID.
    /// </summary>
    Task<AttachmentDto?> GetByIdAsync(int id);

    /// <summary>
    /// Deletes an attachment and its associated file.
    /// </summary>
    Task DeleteAsync(int id);
}

public class AttachmentDto
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? MimeType { get; set; }
    public long? FileSize { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateAttachmentDto
{
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public AttachmentType Type { get; set; } = AttachmentType.File;
    public string? MimeType { get; set; }
    public long? FileSize { get; set; }
    public string? Notes { get; set; }

    // One of these must be set
    public int? InboxItemId { get; set; }
    public int? ActionItemId { get; set; }
    public int? ProjectId { get; set; }
    public int? ReferenceItemId { get; set; }
    public int? SomedayMaybeItemId { get; set; }
}
