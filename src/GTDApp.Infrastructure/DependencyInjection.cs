using GTDApp.Application.Interfaces;
using GTDApp.Infrastructure.Persistence;
using GTDApp.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GTDApp.Infrastructure;

/// <summary>
/// Extension methods for registering infrastructure services.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds infrastructure services to the dependency injection container.
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Get connection string from configuration, with fallback to local SQLite file
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Data Source=gtdapp.db";

        services.AddDbContext<GTDDbContext>(options =>
        {
            // MIGRATION NOTE: To switch to SQL Server, replace UseSqlite with:
            // options.UseSqlServer(connectionString, sqlOptions => { ... });
            options.UseSqlite(connectionString, sqliteOptions =>
            {
                sqliteOptions.MigrationsAssembly(typeof(GTDDbContext).Assembly.FullName);
            });

#if DEBUG
            // Enable detailed errors and sensitive data logging in development
            options.EnableDetailedErrors();
            options.EnableSensitiveDataLogging();
#endif
        });

        // Register application services
        services.AddScoped<IInboxService, InboxService>();
        services.AddScoped<IProcessingService, ProcessingService>();
        services.AddScoped<IContextService, ContextService>();
        services.AddScoped<IActionService, ActionService>();
        services.AddScoped<IProjectService, ProjectService>();

        return services;
    }
}
