using Microsoft.AspNetCore.Mvc;

namespace OpenGTD.Features.Attachments;

/// <summary>
/// API endpoints for Attachments feature.
/// </summary>
public static class AttachmentEndpoints
{
    /// <summary>
    /// Maps attachment-related endpoints to the route group.
    /// </summary>
    public static void MapAttachmentEndpoints(this RouteGroupBuilder group)
    {
        var attachments = group.MapGroup("/attachments")
            .WithTags("Attachments");

        // Get all attachments (for sync)
        attachments.MapGet("/", async (IAttachmentService service) =>
        {
            return Results.Ok(await service.GetAllAsync());
        }).Produces<List<Attachment>>();

        // Get attachments for an inbox item
        attachments.MapGet("/inbox/{inboxItemId:guid}", async (Guid inboxItemId, IAttachmentService service) =>
        {
            return Results.Ok(await service.GetByInboxItemIdAsync(inboxItemId));
        });

        // Get attachments for an action item
        attachments.MapGet("/action/{actionItemId:guid}", async (Guid actionItemId, IAttachmentService service) =>
        {
            return Results.Ok(await service.GetByActionItemIdAsync(actionItemId));
        });

        // Get attachments for a project
        attachments.MapGet("/project/{projectId:guid}", async (Guid projectId, IAttachmentService service) =>
        {
            return Results.Ok(await service.GetByProjectIdAsync(projectId));
        });

        // Get attachments for a reference item
        attachments.MapGet("/reference/{referenceItemId:guid}", async (Guid referenceItemId, IAttachmentService service) =>
        {
            return Results.Ok(await service.GetByReferenceItemIdAsync(referenceItemId));
        });

        // Get attachments for a someday/maybe item
        attachments.MapGet("/someday/{somedayMaybeItemId:guid}", async (Guid somedayMaybeItemId, IAttachmentService service) =>
        {
            return Results.Ok(await service.GetBySomedayMaybeItemIdAsync(somedayMaybeItemId));
        });

        // Upload a file attachment
        attachments.MapPost("/upload", async (
            HttpRequest request,
            IAttachmentService attachmentService,
            IFileStorageService fileStorage) =>
        {
            if (!request.HasFormContentType)
                return Results.BadRequest("Expected multipart/form-data");

            var form = await request.ReadFormAsync();
            var file = form.Files.GetFile("file");

            if (file is null || file.Length == 0)
                return Results.BadRequest("No file provided");

            // Get entity ID from form - one of these must be set
            var inboxItemId = ParseGuid(form["inboxItemId"]);
            var actionItemId = ParseGuid(form["actionItemId"]);
            var projectId = ParseGuid(form["projectId"]);
            var referenceItemId = ParseGuid(form["referenceItemId"]);
            var somedayMaybeItemId = ParseGuid(form["somedayMaybeItemId"]);

            if (!inboxItemId.HasValue && !actionItemId.HasValue && !projectId.HasValue &&
                !referenceItemId.HasValue && !somedayMaybeItemId.HasValue)
            {
                return Results.BadRequest("Must specify an entity ID (inboxItemId, actionItemId, projectId, referenceItemId, or somedayMaybeItemId)");
            }

            // Save file to storage
            await using var stream = file.OpenReadStream();
            var storagePath = await fileStorage.SaveFileAsync(stream, file.FileName, file.ContentType);

            // Create attachment record
            var dto = new CreateAttachmentDto
            {
                FileName = file.FileName,
                FilePath = storagePath,
                MimeType = file.ContentType,
                FileSize = file.Length,
                Type = AttachmentType.File,
                InboxItemId = inboxItemId,
                ActionItemId = actionItemId,
                ProjectId = projectId,
                ReferenceItemId = referenceItemId,
                SomedayMaybeItemId = somedayMaybeItemId
            };

            var attachment = await attachmentService.CreateAsync(dto);
            return Results.Created($"/api/attachments/{attachment.Id}", attachment);
        }).DisableAntiforgery();

        // Create attachment metadata (from PowerSync sync - no file, just metadata)
        attachments.MapPost("/", async (CreateAttachmentFromSyncDto dto, IAttachmentService service) =>
        {
            var attachment = await service.CreateFromSyncAsync(dto);
            return Results.Created($"/api/attachments/{attachment.Id}", attachment);
        });

        // Update attachment metadata (from PowerSync sync)
        attachments.MapPut("/{id:guid}", async (Guid id, UpdateAttachmentFromSyncDto dto, IAttachmentService service) =>
        {
            await service.UpdateFromSyncAsync(id, dto);
            return Results.NoContent();
        });

        // Delete an attachment
        attachments.MapDelete("/{id:guid}", async (Guid id, IAttachmentService service) =>
        {
            await service.DeleteAsync(id);
            return Results.NoContent();
        });

        // Download attachment file content
        attachments.MapGet("/{id:guid}/download", async (
            Guid id,
            IAttachmentService attachmentService,
            IFileStorageService fileStorage) =>
        {
            var attachment = await attachmentService.GetByIdAsync(id);
            if (attachment is null)
                return Results.NotFound();

            // Check if file path is a local placeholder (not yet uploaded)
            if (attachment.FilePath.StartsWith("local://"))
                return Results.NotFound("File not yet uploaded to server");

            var stream = await fileStorage.GetFileAsync(attachment.FilePath);
            if (stream is null)
                return Results.NotFound("File not found in storage");

            return Results.File(
                stream,
                attachment.MimeType ?? "application/octet-stream",
                attachment.FileName);
        });

        // Upload file for existing attachment (from offline queue sync)
        attachments.MapPost("/upload-sync", async (
            HttpRequest request,
            IAttachmentService attachmentService,
            IFileStorageService fileStorage) =>
        {
            if (!request.HasFormContentType)
                return Results.BadRequest("Expected multipart/form-data");

            var form = await request.ReadFormAsync();
            var file = form.Files.GetFile("file");
            var attachmentId = ParseGuid(form["attachmentId"]);

            if (file is null || file.Length == 0)
                return Results.BadRequest("No file provided");

            if (!attachmentId.HasValue)
                return Results.BadRequest("attachmentId is required");

            // Verify attachment exists
            var attachment = await attachmentService.GetByIdAsync(attachmentId.Value);
            if (attachment is null)
                return Results.NotFound($"Attachment {attachmentId} not found");

            // Save file to storage
            await using var stream = file.OpenReadStream();
            var storagePath = await fileStorage.SaveFileAsync(stream, file.FileName, file.ContentType);

            // Update attachment with server file path
            await attachmentService.UpdateFilePathAsync(attachmentId.Value, storagePath);

            return Results.Ok(new { filePath = storagePath });
        }).DisableAntiforgery();
    }

    private static Guid? ParseGuid(string? value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        return Guid.TryParse(value, out var result) ? result : null;
    }
}
