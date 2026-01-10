using GTDApp.Web;
using Microsoft.AspNetCore.Mvc;

namespace GTDApp.Features.Attachments;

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
        var attachments = group.MapGroup("/attachments");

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

        // Delete an attachment
        attachments.MapDelete("/{id:guid}", async (Guid id, IAttachmentService service) =>
        {
            await service.DeleteAsync(id);
            return Results.NoContent();
        });
    }

    private static Guid? ParseGuid(string? value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        return Guid.TryParse(value, out var result) ? result : null;
    }
}
