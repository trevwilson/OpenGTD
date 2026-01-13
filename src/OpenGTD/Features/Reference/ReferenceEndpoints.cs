using Microsoft.AspNetCore.Mvc;

namespace OpenGTD.Features.Reference;

/// <summary>
/// API endpoints for Reference feature.
/// </summary>
public static class ReferenceEndpoints
{
    /// <summary>
    /// Maps reference-related endpoints to the route group.
    /// </summary>
    public static void MapReferenceEndpoints(this RouteGroupBuilder group)
    {
        var reference = group.MapGroup("/reference")
            .WithTags("Reference");

        reference.MapGet("/", async (IReferenceService service, [FromQuery] string? tag, [FromQuery] string? search) =>
        {
            return Results.Ok(await service.GetAllAsync(tag, search));
        });

        reference.MapGet("/{id:guid}", async (Guid id, IReferenceService service) =>
        {
            var item = await service.GetByIdAsync(id);
            return item is null ? Results.NotFound() : Results.Ok(item);
        });

        reference.MapPost("/", async ([FromBody] ReferenceItem dto, IReferenceService service) =>
        {
            var item = await service.CreateAsync(dto);
            return Results.Created($"/api/reference/{item.Id}", item);
        });

        reference.MapPut("/{id:guid}", async (Guid id, [FromBody] ReferenceItem dto, IReferenceService service) =>
        {
            var item = await service.UpdateAsync(id, dto);
            return Results.Ok(item);
        });

        reference.MapDelete("/{id:guid}", async (Guid id, IReferenceService service) =>
        {
            await service.DeleteAsync(id);
            return Results.NoContent();
        });

        // Tag endpoints
        var tags = group.MapGroup("/tags")
            .WithTags("Tags");

        tags.MapGet("/", async (IReferenceService service) =>
        {
            return Results.Ok(await service.GetAllTagsAsync());
        }).Produces<List<Tag>>();

        tags.MapGet("/{id:guid}", async (Guid id, IReferenceService service) =>
        {
            var tag = await service.GetTagByIdAsync(id);
            return tag is null ? Results.NotFound() : Results.Ok(tag);
        }).Produces<Tag>();

        tags.MapPost("/", async ([FromBody] Tag dto, IReferenceService service) =>
        {
            var tag = await service.CreateTagAsync(dto);
            return Results.Created($"/api/tags/{tag.Id}", tag);
        });

        tags.MapPut("/{id:guid}", async (Guid id, [FromBody] Tag dto, IReferenceService service) =>
        {
            var tag = await service.UpdateTagAsync(id, dto);
            return Results.Ok(tag);
        });

        tags.MapDelete("/{id:guid}", async (Guid id, IReferenceService service) =>
        {
            await service.DeleteTagAsync(id);
            return Results.NoContent();
        });

        // ReferenceTag junction table endpoint (for sync)
        tags.MapGet("/associations", async (IReferenceService service) =>
        {
            return Results.Ok(await service.GetAllReferenceTagsAsync());
        }).Produces<List<ReferenceTag>>();
    }
}
