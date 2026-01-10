using GTDApp.Web;
using Microsoft.AspNetCore.Mvc;

namespace GTDApp.Features.Reference;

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
        var reference = group.MapGroup("/reference");

        reference.MapGet("/", async (IReferenceService service, [FromQuery] string? tag, [FromQuery] string? search) =>
        {
            return Results.Ok(await service.GetAllAsync(tag, search));
        });

        reference.MapGet("/tags", async (IReferenceService service) =>
        {
            return Results.Ok(await service.GetAllTagsAsync());
        });

        reference.MapGet("/{id:guid}", async (Guid id, IReferenceService service) =>
        {
            var item = await service.GetByIdAsync(id);
            return item is null ? Results.NotFound() : Results.Ok(item);
        });

        reference.MapPost("/", async ([FromBody] UpdateReferenceItemDto dto, IReferenceService service) =>
        {
            var item = await service.CreateAsync(dto);
            return Results.Created($"/api/reference/{item.Id}", item);
        });

        reference.MapPut("/{id:guid}", async (Guid id, [FromBody] UpdateReferenceItemDto dto, IReferenceService service) =>
        {
            var item = await service.UpdateAsync(id, dto);
            return Results.Ok(item);
        });

        reference.MapDelete("/{id:guid}", async (Guid id, IReferenceService service) =>
        {
            await service.DeleteAsync(id);
            return Results.NoContent();
        });
    }
}
