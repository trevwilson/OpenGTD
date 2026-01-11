using GTDApp.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GTDApp.Features.Attachments;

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
