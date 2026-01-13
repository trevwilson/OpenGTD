using OpenGTD.Web;
using Microsoft.AspNetCore.Mvc;

namespace OpenGTD.Features.Projects;

/// <summary>
/// API endpoints for Projects feature.
/// </summary>
public static class ProjectEndpoints
{
    /// <summary>
    /// Maps project-related endpoints to the route group.
    /// </summary>
    public static void MapProjectsEndpoints(this RouteGroupBuilder group)
    {
        var projects = group.MapGroup("/projects")
            .WithTags("Projects");

        projects.MapGet("/", async (IProjectService service, [FromQuery] ProjectStatus? status) =>
        {
            return Results.Ok(await service.GetAllProjectsAsync(status));
        });

        projects.MapGet("/active", async (IProjectService service) =>
        {
            return Results.Ok(await service.GetActiveProjectsAsync());
        });

        projects.MapGet("/{id:guid}", async (Guid id, IProjectService service) =>
        {
            var project = await service.GetByIdAsync(id);
            return project is null ? Results.NotFound() : Results.Ok(project);
        });

        projects.MapPost("/", async ([FromBody] Project input, IProjectService service) =>
        {
            var project = await service.CreateAsync(input);
            return Results.Created($"/api/projects/{project.Id}", project);
        });

        projects.MapPut("/{id:guid}", async (Guid id, [FromBody] Project input, IProjectService service) =>
        {
            var project = await service.UpdateAsync(id, input);
            return Results.Ok(project);
        });

        projects.MapPost("/{id:guid}/complete", async (Guid id, IProjectService service) =>
        {
            await service.CompleteAsync(id);
            return Results.NoContent();
        });

        projects.MapDelete("/{id:guid}", async (Guid id, IProjectService service) =>
        {
            await service.DeleteAsync(id);
            return Results.NoContent();
        });
    }
}
