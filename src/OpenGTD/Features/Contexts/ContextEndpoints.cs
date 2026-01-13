using OpenGTD.Web;
using Microsoft.AspNetCore.Mvc;

namespace OpenGTD.Features.Contexts;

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
        var contexts = group.MapGroup("/contexts")
            .WithTags("Contexts");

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

        contexts.MapPost("/", async ([FromBody] Context input, IContextService service) =>
        {
            var context = await service.CreateAsync(input);
            return Results.Created($"/api/contexts/{context.Id}", context);
        });

        contexts.MapPut("/{id:guid}", async (Guid id, [FromBody] Context input, IContextService service) =>
        {
            var context = await service.UpdateAsync(id, input);
            return Results.Ok(context);
        });

        contexts.MapDelete("/{id:guid}", async (Guid id, IContextService service) =>
        {
            await service.DeleteAsync(id);
            return Results.NoContent();
        });
    }
}
