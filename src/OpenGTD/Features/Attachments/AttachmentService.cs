using OpenGTD.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace OpenGTD.Features.Attachments;

public class AttachmentService : IAttachmentService
{
    private readonly GTDDbContext _context;
    private readonly IFileStorageService _fileStorageService;
    private readonly ILogger<AttachmentService> _logger;

    public AttachmentService(
        GTDDbContext context,
        IFileStorageService fileStorageService,
        ILogger<AttachmentService> logger)
    {
        _context = context;
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    public async Task<List<Attachment>> GetAllAsync()
    {
        return await _context.Attachments.ToListAsync();
    }

    public async Task<AttachmentDto> CreateAsync(CreateAttachmentDto dto)
    {
        _logger.LogInformation("Creating attachment: {FileName}", dto.FileName);

        

        var attachment = new Attachment
        {
            FileName = dto.FileName,
            FilePath = dto.FilePath,
            Type = dto.Type,
            MimeType = dto.MimeType,
            FileSize = dto.FileSize,
            Notes = dto.Notes,
            InboxItemId = dto.InboxItemId,
            ActionItemId = dto.ActionItemId,
            ProjectId = dto.ProjectId,
            ReferenceItemId = dto.ReferenceItemId,
            SomedayMaybeItemId = dto.SomedayMaybeItemId
        };

        _context.Attachments.Add(attachment);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Created attachment with ID: {AttachmentId}", attachment.Id);

        return MapToDto(attachment);
    }

    public async Task<List<AttachmentDto>> GetByInboxItemIdAsync(Guid inboxItemId)
    {
        
        return await _context.Attachments
            .Where(a => a.InboxItemId == inboxItemId)
            .OrderBy(a => a.CreatedAt)
            .Select(a => MapToDto(a))
            .ToListAsync();
    }

    public async Task<List<AttachmentDto>> GetByActionItemIdAsync(Guid actionItemId)
    {
        
        return await _context.Attachments
            .Where(a => a.ActionItemId == actionItemId)
            .OrderBy(a => a.CreatedAt)
            .Select(a => MapToDto(a))
            .ToListAsync();
    }

    public async Task<List<AttachmentDto>> GetByProjectIdAsync(Guid projectId)
    {
        
        return await _context.Attachments
            .Where(a => a.ProjectId == projectId)
            .OrderBy(a => a.CreatedAt)
            .Select(a => MapToDto(a))
            .ToListAsync();
    }

    public async Task<List<AttachmentDto>> GetByReferenceItemIdAsync(Guid referenceItemId)
    {
        
        return await _context.Attachments
            .Where(a => a.ReferenceItemId == referenceItemId)
            .OrderBy(a => a.CreatedAt)
            .Select(a => MapToDto(a))
            .ToListAsync();
    }

    public async Task<List<AttachmentDto>> GetBySomedayMaybeItemIdAsync(Guid somedayMaybeItemId)
    {
        
        return await _context.Attachments
            .Where(a => a.SomedayMaybeItemId == somedayMaybeItemId)
            .OrderBy(a => a.CreatedAt)
            .Select(a => MapToDto(a))
            .ToListAsync();
    }

    public async Task<AttachmentDto?> GetByIdAsync(Guid id)
    {
        
        var attachment = await _context.Attachments.FindAsync(id);
        return attachment is null ? null : MapToDto(attachment);
    }

    public async Task DeleteAsync(Guid id)
    {
        _logger.LogInformation("Deleting attachment with ID: {AttachmentId}", id);

        
        var attachment = await _context.Attachments.FindAsync(id);

        if (attachment == null)
        {
            _logger.LogWarning("Attachment not found: {AttachmentId}", id);
            return;
        }

        // Delete the physical file if it exists
        if (!string.IsNullOrEmpty(attachment.FilePath))
        {
            var deleted = await _fileStorageService.DeleteFileAsync(attachment.FilePath);
            if (!deleted)
            {
                _logger.LogWarning("Could not delete file for attachment {AttachmentId}: {FilePath}",
                    id, attachment.FilePath);
            }
        }

        _context.Attachments.Remove(attachment);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Deleted attachment with ID: {AttachmentId}", id);
    }

    public async Task UpdateFilePathAsync(Guid id, string filePath)
    {
        _logger.LogInformation("Updating file path for attachment {AttachmentId} to {FilePath}", id, filePath);

        var attachment = await _context.Attachments.FindAsync(id);
        if (attachment == null)
        {
            _logger.LogWarning("Attachment not found for file path update: {AttachmentId}", id);
            throw new InvalidOperationException($"Attachment {id} not found");
        }

        // Delete old local placeholder file if it was a local:// path
        // (the actual file is in IndexedDB on the client, nothing to delete server-side)

        attachment.FilePath = filePath;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Updated file path for attachment {AttachmentId}", id);
    }

    public async Task<AttachmentDto> CreateFromSyncAsync(CreateAttachmentFromSyncDto dto)
    {
        _logger.LogInformation("Creating/updating attachment from sync: {FileName} with ID {Id}", dto.FileName, dto.Id);

        // Check if attachment already exists (upsert behavior for sync idempotency)
        var existingAttachment = await _context.Attachments.FindAsync(dto.Id);
        if (existingAttachment != null)
        {
            _logger.LogInformation("Attachment {AttachmentId} already exists, updating instead", dto.Id);
            existingAttachment.FileName = dto.FileName;
            existingAttachment.FilePath = dto.FilePath;
            existingAttachment.Type = (AttachmentType)dto.Type;
            existingAttachment.MimeType = dto.MimeType;
            existingAttachment.FileSize = dto.FileSize;
            existingAttachment.Notes = dto.Notes;
            existingAttachment.InboxItemId = dto.InboxItemId;
            existingAttachment.ActionItemId = dto.ActionItemId;
            existingAttachment.ProjectId = dto.ProjectId;
            existingAttachment.ReferenceItemId = dto.ReferenceItemId;
            existingAttachment.SomedayMaybeItemId = dto.SomedayMaybeItemId;
            await _context.SaveChangesAsync();
            return MapToDto(existingAttachment);
        }

        var attachment = new Attachment
        {
            Id = dto.Id,
            FileName = dto.FileName,
            FilePath = dto.FilePath,
            Type = (AttachmentType)dto.Type,
            MimeType = dto.MimeType,
            FileSize = dto.FileSize,
            Notes = dto.Notes,
            InboxItemId = dto.InboxItemId,
            ActionItemId = dto.ActionItemId,
            ProjectId = dto.ProjectId,
            ReferenceItemId = dto.ReferenceItemId,
            SomedayMaybeItemId = dto.SomedayMaybeItemId
        };

        // Set CreatedAt if provided, otherwise use default
        if (dto.CreatedAt.HasValue)
        {
            attachment.CreatedAt = dto.CreatedAt.Value;
        }

        _context.Attachments.Add(attachment);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Created attachment from sync with ID: {AttachmentId}", attachment.Id);

        return MapToDto(attachment);
    }

    public async Task UpdateFromSyncAsync(Guid id, UpdateAttachmentFromSyncDto dto)
    {
        _logger.LogInformation("Updating attachment from sync: {AttachmentId}", id);

        var attachment = await _context.Attachments.FindAsync(id);
        if (attachment == null)
        {
            // If attachment doesn't exist, create it (upsert behavior for sync)
            _logger.LogInformation("Attachment {AttachmentId} not found, creating from sync", id);
            await CreateFromSyncAsync(new CreateAttachmentFromSyncDto
            {
                Id = dto.Id,
                FileName = dto.FileName,
                FilePath = dto.FilePath,
                Type = dto.Type,
                MimeType = dto.MimeType,
                FileSize = dto.FileSize,
                Notes = dto.Notes,
                InboxItemId = dto.InboxItemId,
                ActionItemId = dto.ActionItemId,
                ProjectId = dto.ProjectId,
                ReferenceItemId = dto.ReferenceItemId,
                SomedayMaybeItemId = dto.SomedayMaybeItemId
            });
            return;
        }

        attachment.FileName = dto.FileName;
        attachment.FilePath = dto.FilePath;
        attachment.Type = (AttachmentType)dto.Type;
        attachment.MimeType = dto.MimeType;
        attachment.FileSize = dto.FileSize;
        attachment.Notes = dto.Notes;
        attachment.InboxItemId = dto.InboxItemId;
        attachment.ActionItemId = dto.ActionItemId;
        attachment.ProjectId = dto.ProjectId;
        attachment.ReferenceItemId = dto.ReferenceItemId;
        attachment.SomedayMaybeItemId = dto.SomedayMaybeItemId;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Updated attachment from sync: {AttachmentId}", id);
    }

    private static AttachmentDto MapToDto(Attachment attachment) => new()
    {
        Id = attachment.Id,
        FileName = attachment.FileName,
        FilePath = attachment.FilePath,
        Type = attachment.Type.ToString(),
        MimeType = attachment.MimeType,
        FileSize = attachment.FileSize,
        Notes = attachment.Notes,
        CreatedAt = attachment.CreatedAt
    };
}
