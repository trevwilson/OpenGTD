using GTDApp.Web;
using Microsoft.AspNetCore.Mvc;

namespace GTDApp.Features.Actions;

/// <summary>
/// API endpoints for Actions feature.
/// </summary>
public static class ActionEndpoints
{
    /// <summary>
    /// Maps action-related endpoints to the route group.
    /// </summary>
    public static void MapActionsEndpoints(this RouteGroupBuilder group)
    {
        var actions = group.MapGroup("/actions");

        actions.MapGet("/", async (IActionService service, [FromQuery] ActionItemStatus? status) =>
        {
            var filter = new ActionFilterDto { Status = status };
            return Results.Ok(await service.GetAllActionsAsync(filter));
        });

        actions.MapGet("/next", async (IActionService service) =>
        {
            return Results.Ok(await service.GetNextActionsAsync());
        });

        actions.MapGet("/{id:guid}", async (Guid id, IActionService service) =>
        {
            var action = await service.GetByIdAsync(id);
            return action is null ? Results.NotFound() : Results.Ok(action);
        });

        actions.MapPost("/", async ([FromBody] ActionItemDto dto, IActionService service) =>
        {
            var action = await service.CreateAsync(dto);
            return Results.Created($"/api/actions/{action.Id}", action);
        });

        actions.MapPut("/{id:guid}", async (Guid id, [FromBody] ActionItemDto dto, IActionService service) =>
        {
            var action = await service.UpdateAsync(id, dto);
            return Results.Ok(action);
        });

        actions.MapPost("/{id:guid}/complete", async (Guid id, IActionService service) =>
        {
            await service.CompleteAsync(id);
            return Results.NoContent();
        });
    }
}
