using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace OpenGTD.Features.Recurrence;

/// <summary>
/// API endpoints for Recurrence feature.
/// </summary>
public static class RecurrenceEndpoints
{
    /// <summary>
    /// Maps recurrence-related endpoints to the route group.
    /// </summary>
    public static void MapRecurrenceEndpoints(this RouteGroupBuilder group)
    {
        var recurrence = group.MapGroup("/recurrence")
            .WithTags("Recurrence");

        // List all patterns
        recurrence.MapGet("/", async (IRecurrenceService service) =>
        {
            return Results.Ok(await service.GetAllAsync());
        }).Produces<List<RecurrencePattern>>();

        // Get pattern by ID
        recurrence.MapGet("/{id:guid}", async (Guid id, IRecurrenceService service) =>
        {
            var pattern = await service.GetByIdAsync(id);
            return pattern is null ? Results.NotFound() : Results.Ok(pattern);
        }).Produces<RecurrencePattern>();

        // Create pattern (manual - no instances created server-side)
        recurrence.MapPost("/", async (
            [FromBody] CreateRecurrencePatternDto dto,
            IRecurrenceService service,
            IValidator<CreateRecurrencePatternDto> validator) =>
        {
            await validator.ValidateAndThrowAsync(dto);
            var pattern = await service.CreateAsync(dto);
            return Results.Created($"/api/recurrence/{pattern.Id}", pattern);
        }).Produces<RecurrencePattern>();

        // Update pattern (manual)
        recurrence.MapPut("/{id:guid}", async (
            Guid id,
            [FromBody] UpdateRecurrencePatternDto dto,
            IRecurrenceService service,
            IValidator<UpdateRecurrencePatternDto> validator) =>
        {
            await validator.ValidateAndThrowAsync(dto);
            var pattern = await service.UpdateAsync(id, dto);
            return Results.Ok(pattern);
        }).Produces<RecurrencePattern>();

        // Create pattern from PowerSync sync (full state)
        recurrence.MapPost("/sync", async (
            [FromBody] CreateRecurrencePatternFromSyncDto dto,
            IRecurrenceService service) =>
        {
            var pattern = await service.CreateFromSyncAsync(dto);
            return Results.Created($"/api/recurrence/{pattern.Id}", pattern);
        }).Produces<RecurrencePattern>();

        // Update pattern from PowerSync sync (full state)
        recurrence.MapPut("/sync/{id:guid}", async (
            Guid id,
            [FromBody] UpdateRecurrencePatternFromSyncDto dto,
            IRecurrenceService service) =>
        {
            await service.UpdateFromSyncAsync(id, dto);
            return Results.NoContent();
        });

        // Deactivate pattern (stop future occurrences)
        recurrence.MapPost("/{id:guid}/deactivate", async (Guid id, IRecurrenceService service) =>
        {
            await service.DeactivateAsync(id);
            return Results.NoContent();
        });

        // Reactivate pattern
        recurrence.MapPost("/{id:guid}/reactivate", async (Guid id, IRecurrenceService service) =>
        {
            await service.ReactivateAsync(id);
            return Results.NoContent();
        });

        // Delete pattern
        recurrence.MapDelete("/{id:guid}", async (Guid id, IRecurrenceService service) =>
        {
            await service.DeleteAsync(id);
            return Results.NoContent();
        });
    }
}
