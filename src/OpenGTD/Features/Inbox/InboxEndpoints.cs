using OpenGTD.Web;
using Microsoft.AspNetCore.Mvc;

namespace OpenGTD.Features.Inbox;

/// <summary>
/// API endpoints for Inbox feature.
/// </summary>
public static class InboxEndpoints
{
    /// <summary>
    /// Maps inbox-related endpoints to the route group.
    /// </summary>
    public static void MapInboxEndpoints(this RouteGroupBuilder group)
    {
        var inbox = group.MapGroup("/inbox")
            .WithTags("Inbox");

        inbox.MapGet("/", async (IInboxService service) =>
        {
            return Results.Ok(await service.GetUnprocessedItemsAsync());
        });

        inbox.MapGet("/count", async (IInboxService service) =>
        {
            return Results.Ok(new { count = await service.GetUnprocessedCountAsync() });
        });

        inbox.MapGet("/next", async (IInboxService service) =>
        {
            var item = await service.GetNextUnprocessedItemAsync();
            return item is null ? Results.NotFound() : Results.Ok(item);
        });

        inbox.MapGet("/{id:guid}", async (Guid id, IInboxService service) =>
        {
            var item = await service.GetByIdAsync(id);
            return item is null ? Results.NotFound() : Results.Ok(item);
        });

        inbox.MapPost("/", async ([FromBody] InboxItem dto, IInboxService service) =>
        {
            var item = await service.CreateAsync(dto);
            return Results.Created($"/api/inbox/{item.Id}", item);
        });

        inbox.MapDelete("/{id:guid}", async (Guid id, IInboxService service) =>
        {
            await service.DeleteAsync(id);
            return Results.NoContent();
        });
    }
}
