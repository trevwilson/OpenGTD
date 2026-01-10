using GTDApp.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GTDApp.Features.Attachments;

public class AttachmentService : IAttachmentService
{
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly IFileStorageService _fileStorageService;
    private readonly ILogger<AttachmentService> _logger;

    public AttachmentService(
        IDbContextFactory<GTDDbContext> contextFactory,
        IFileStorageService fileStorageService,
        ILogger<AttachmentService> logger)
    {
        _contextFactory = contextFactory;
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    public async Task<AttachmentDto> CreateAsync(CreateAttachmentDto dto)
    {
        _logger.LogInformation("Creating attachment: {FileName}", dto.FileName);

        await using var context = _contextFactory.CreateDbContext();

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

        context.Attachments.Add(attachment);
        await context.SaveChangesAsync();

        _logger.LogInformation("Created attachment with ID: {AttachmentId}", attachment.Id);

        return MapToDto(attachment);
    }

    public async Task<List<AttachmentDto>> GetByInboxItemIdAsync(Guid inboxItemId)
    {
        await using var context = _contextFactory.CreateDbContext();
        return await context.Attachments
            .Where(a => a.InboxItemId == inboxItemId)
            .OrderBy(a => a.CreatedAt)
            .Select(a => MapToDto(a))
            .ToListAsync();
    }

    public async Task<List<AttachmentDto>> GetByActionItemIdAsync(Guid actionItemId)
    {
        await using var context = _contextFactory.CreateDbContext();
        return await context.Attachments
            .Where(a => a.ActionItemId == actionItemId)
            .OrderBy(a => a.CreatedAt)
            .Select(a => MapToDto(a))
            .ToListAsync();
    }

    public async Task<List<AttachmentDto>> GetByProjectIdAsync(Guid projectId)
    {
        await using var context = _contextFactory.CreateDbContext();
        return await context.Attachments
            .Where(a => a.ProjectId == projectId)
            .OrderBy(a => a.CreatedAt)
            .Select(a => MapToDto(a))
            .ToListAsync();
    }

    public async Task<List<AttachmentDto>> GetByReferenceItemIdAsync(Guid referenceItemId)
    {
        await using var context = _contextFactory.CreateDbContext();
        return await context.Attachments
            .Where(a => a.ReferenceItemId == referenceItemId)
            .OrderBy(a => a.CreatedAt)
            .Select(a => MapToDto(a))
            .ToListAsync();
    }

    public async Task<List<AttachmentDto>> GetBySomedayMaybeItemIdAsync(Guid somedayMaybeItemId)
    {
        await using var context = _contextFactory.CreateDbContext();
        return await context.Attachments
            .Where(a => a.SomedayMaybeItemId == somedayMaybeItemId)
            .OrderBy(a => a.CreatedAt)
            .Select(a => MapToDto(a))
            .ToListAsync();
    }

    public async Task<AttachmentDto?> GetByIdAsync(Guid id)
    {
        await using var context = _contextFactory.CreateDbContext();
        var attachment = await context.Attachments.FindAsync(id);
        return attachment is null ? null : MapToDto(attachment);
    }

    public async Task DeleteAsync(Guid id)
    {
        _logger.LogInformation("Deleting attachment with ID: {AttachmentId}", id);

        await using var context = _contextFactory.CreateDbContext();
        var attachment = await context.Attachments.FindAsync(id);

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

        context.Attachments.Remove(attachment);
        await context.SaveChangesAsync();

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
