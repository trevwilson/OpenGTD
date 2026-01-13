using OpenGTD.Features.Actions.Dependencies;
using Microsoft.AspNetCore.Mvc;

namespace OpenGTD.Features.Actions;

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
        var actions = group.MapGroup("/actions")
            .WithTags("Actions");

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

        actions.MapPost("/", async ([FromBody] ActionItem dto, IActionService service) =>
        {
            var action = await service.CreateAsync(dto);
            return Results.Created($"/api/actions/{action.Id}", action);
        });

        actions.MapPut("/{id:guid}", async (Guid id, [FromBody] ActionItem dto, IActionService service) =>
        {
            var action = await service.UpdateAsync(id, dto);
            return Results.Ok(action);
        });

        actions.MapPost("/{id:guid}/complete", async (Guid id, IActionService service) =>
        {
            await service.CompleteAsync(id);
            return Results.NoContent();
        });

        // Task dependency endpoints
        var dependencies = group.MapGroup("/dependencies")
            .WithTags("Dependencies");

        dependencies.MapGet("/", async (IActionService service) =>
        {
            return Results.Ok(await service.GetAllDependenciesAsync());
        }).Produces<List<TaskDependency>>();

        dependencies.MapGet("/{taskId:guid}", async (Guid taskId, IActionService service) =>
        {
            return Results.Ok(await service.GetDependenciesAsync(taskId));
        }).Produces<List<TaskDependency>>();

        dependencies.MapPost("/", async ([FromBody] TaskDependency dto, IActionService service) =>
        {
            var dependency = await service.AddDependencyAsync(dto.DependentTaskId, dto.PrerequisiteTaskId);
            return Results.Created($"/api/dependencies/{dto.DependentTaskId}/{dto.PrerequisiteTaskId}", dependency);
        });

        dependencies.MapDelete("/{dependentTaskId:guid}/{prerequisiteTaskId:guid}",
            async (Guid dependentTaskId, Guid prerequisiteTaskId, IActionService service) =>
        {
            await service.RemoveDependencyAsync(dependentTaskId, prerequisiteTaskId);
            return Results.NoContent();
        });
    }
}
