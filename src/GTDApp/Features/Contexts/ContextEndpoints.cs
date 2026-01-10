using GTDApp.Web;
using Microsoft.AspNetCore.Mvc;

namespace GTDApp.Features.Contexts;

/// <summary>
/// API endpoints for Contexts feature.
/// </summary>
public static class ContextEndpoints
{
    /// <summary>
    /// Maps context-related endpoints to the route group.
    /// </summary>
    public static void MapContextsEndpoints(this RouteGroupBuilder group)
    {
        var contexts = group.MapGroup("/contexts");

        contexts.MapGet("/", async (IContextService service) =>
        {
            return Results.Ok(await service.GetAllAsync());
        });

        contexts.MapGet("/active", async (IContextService service) =>
        {
            return Results.Ok(await service.GetActiveContextsAsync());
        });

        contexts.MapGet("/{id:guid}", async (Guid id, IContextService service) =>
        {
            var context = await service.GetByIdAsync(id);
            return context is null ? Results.NotFound() : Results.Ok(context);
        });

        contexts.MapPost("/", async ([FromBody] CreateContextDto dto, IContextService service) =>
        {
            var context = await service.CreateAsync(dto);
            return Results.Created($"/api/contexts/{context.Id}", context);
        });

        contexts.MapPut("/{id:guid}", async (Guid id, [FromBody] UpdateContextDto dto, IContextService service) =>
        {
            var context = await service.UpdateAsync(id, dto);
            return Results.Ok(context);
        });

        contexts.MapDelete("/{id:guid}", async (Guid id, IContextService service) =>
        {
            await service.DeleteAsync(id);
            return Results.NoContent();
        });
    }
}
