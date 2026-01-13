using OpenGTD.Web;
using Microsoft.AspNetCore.Mvc;

namespace OpenGTD.Features.SomedayMaybe;

/// <summary>
/// API endpoints for Someday/Maybe feature.
/// </summary>
public static class SomedayMaybeEndpoints
{
    /// <summary>
    /// Maps someday/maybe-related endpoints to the route group.
    /// </summary>
    public static void MapSomedayMaybeEndpoints(this RouteGroupBuilder group)
    {
        var somedayMaybe = group.MapGroup("/someday-maybe")
            .WithTags("Someday/Maybe");

        somedayMaybe.MapGet("/", async (ISomedayMaybeService service, [FromQuery] string? category) =>
        {
            return Results.Ok(await service.GetAllAsync(category));
        });

        somedayMaybe.MapGet("/categories", async (ISomedayMaybeService service) =>
        {
            return Results.Ok(await service.GetCategoriesAsync());
        });

        somedayMaybe.MapGet("/due-for-review", async (ISomedayMaybeService service) =>
        {
            return Results.Ok(await service.GetItemsDueForReviewAsync());
        });

        somedayMaybe.MapGet("/{id:guid}", async (Guid id, ISomedayMaybeService service) =>
        {
            var item = await service.GetByIdAsync(id);
            return item is null ? Results.NotFound() : Results.Ok(item);
        });

        somedayMaybe.MapPost("/", async ([FromBody] SomedayMaybeItem dto, ISomedayMaybeService service) =>
        {
            var item = await service.CreateAsync(dto);
            return Results.Created($"/api/someday-maybe/{item.Id}", item);
        });

        somedayMaybe.MapPut("/{id:guid}", async (Guid id, [FromBody] SomedayMaybeItem dto, ISomedayMaybeService service) =>
        {
            var item = await service.UpdateAsync(id, dto);
            return Results.Ok(item);
        });

        somedayMaybe.MapPost("/{id:guid}/convert-to-action", async (Guid id, [FromBody] ConvertSomedayMaybeToActionDto dto, ISomedayMaybeService service) =>
        {
            var action = await service.ConvertToActionAsync(id, dto);
            return Results.Ok(action);
        });

        somedayMaybe.MapDelete("/{id:guid}", async (Guid id, ISomedayMaybeService service) =>
        {
            await service.DeleteAsync(id);
            return Results.NoContent();
        });
    }
}
