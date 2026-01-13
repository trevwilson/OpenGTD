using OpenGTD.Web;

namespace OpenGTD.Features.Admin;

/// <summary>
/// API endpoints for Admin/seed data operations.
/// </summary>
public static class AdminEndpoints
{
    /// <summary>
    /// Maps admin-related endpoints to the route group.
    /// </summary>
    public static void MapAdminEndpoints(this RouteGroupBuilder group)
    {
        var admin = group.MapGroup("/admin")
            .WithTags("Admin");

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
