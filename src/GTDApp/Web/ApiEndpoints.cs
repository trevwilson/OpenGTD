using GTDApp.Features.Actions;
using GTDApp.Features.Admin;
using GTDApp.Features.Contexts;
using GTDApp.Features.Inbox;
using GTDApp.Features.Projects;
using GTDApp.Features.Reference;
using GTDApp.Features.SomedayMaybe;
using Microsoft.AspNetCore.Mvc;

namespace GTDApp.Web;

/// <summary>
/// Minimal API endpoints for the React frontend.
/// These mirror the existing Blazor service layer.
/// </summary>
public static class ApiEndpoints
{
    public static void MapApiEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api");

        // Actions
        api.MapActionsEndpoints();

        // Projects
        api.MapProjectsEndpoints();

        // Contexts
        api.MapContextsEndpoints();

        // Inbox
        api.MapInboxEndpoints();

        // Reference
        api.MapReferenceEndpoints();

        // Someday/Maybe
        api.MapSomedayMaybeEndpoints();

        // Admin (seed data)
        api.MapAdminEndpoints();
    }

    private static void MapActionsEndpoints(this RouteGroupBuilder group)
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

    private static void MapProjectsEndpoints(this RouteGroupBuilder group)
    {
        var projects = group.MapGroup("/projects");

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

        projects.MapPost("/", async ([FromBody] CreateProjectDto dto, IProjectService service) =>
        {
            var project = await service.CreateAsync(dto);
            return Results.Created($"/api/projects/{project.Id}", project);
        });

        projects.MapPut("/{id:guid}", async (Guid id, [FromBody] UpdateProjectDto dto, IProjectService service) =>
        {
            var project = await service.UpdateAsync(id, dto);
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

    private static void MapContextsEndpoints(this RouteGroupBuilder group)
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

    private static void MapInboxEndpoints(this RouteGroupBuilder group)
    {
        var inbox = group.MapGroup("/inbox");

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

        inbox.MapPost("/", async ([FromBody] CreateInboxItemDto dto, IInboxService service) =>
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

    private static void MapReferenceEndpoints(this RouteGroupBuilder group)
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

    private static void MapSomedayMaybeEndpoints(this RouteGroupBuilder group)
    {
        var somedayMaybe = group.MapGroup("/someday-maybe");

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

        somedayMaybe.MapPost("/", async ([FromBody] UpdateSomedayMaybeDto dto, ISomedayMaybeService service) =>
        {
            var item = await service.CreateAsync(dto);
            return Results.Created($"/api/someday-maybe/{item.Id}", item);
        });

        somedayMaybe.MapPut("/{id:guid}", async (Guid id, [FromBody] UpdateSomedayMaybeDto dto, ISomedayMaybeService service) =>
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

    private static void MapAdminEndpoints(this RouteGroupBuilder group)
    {
        var admin = group.MapGroup("/admin");

        admin.MapGet("/stats", async (DatabaseSeeder seeder) =>
        {
            return Results.Ok(await seeder.GetStatsAsync());
        });

        admin.MapPost("/seed/{option}", async (string option, DatabaseSeeder seeder) =>
        {
            if (!Enum.TryParse<SeedDataOption>(option, ignoreCase: true, out var seedOption))
            {
                return Results.BadRequest($"Invalid seed option: {option}");
            }

            switch (seedOption)
            {
                case SeedDataOption.Minimal:
                    await seeder.SeedMinimalAsync();
                    break;
                case SeedDataOption.Comprehensive:
                    await seeder.SeedComprehensiveAsync();
                    break;
                case SeedDataOption.UITesting:
                    await seeder.SeedUITestingAsync();
                    break;
                case SeedDataOption.LoadTesting:
                    await seeder.SeedLoadTestingAsync();
                    break;
                default:
                    return Results.BadRequest($"Cannot seed with option: {option}");
            }

            return Results.Ok(new { message = $"Seeded with {option} data" });
        });

        admin.MapPost("/clear", async (DatabaseSeeder seeder) =>
        {
            await seeder.ClearAllDataAsync();
            return Results.Ok(new { message = "Database cleared" });
        });

        admin.MapPost("/reset/{option}", async (string option, DatabaseSeeder seeder) =>
        {
            if (!Enum.TryParse<SeedDataOption>(option, ignoreCase: true, out var seedOption))
            {
                return Results.BadRequest($"Invalid seed option: {option}");
            }

            await seeder.ResetAndSeedAsync(seedOption);
            return Results.Ok(new { message = $"Database reset and seeded with {option} data" });
        });

        admin.MapGet("/export", async (DatabaseSeeder seeder) =>
        {
            var json = await seeder.ExportDatabaseAsync();
            return Results.Text(json, "application/json");
        });

        admin.MapPost("/import", async (HttpRequest request, DatabaseSeeder seeder) =>
        {
            using var reader = new StreamReader(request.Body);
            var json = await reader.ReadToEndAsync();
            await seeder.ImportDatabaseAsync(json);
            return Results.Ok(new { message = "Database imported successfully" });
        });
    }
}
