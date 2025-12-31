using FluentValidation;
using GTDApp.Features.Actions;
using GTDApp.Features.Admin;
using GTDApp.Features.Attachments;
using GTDApp.Features.Contexts;
using GTDApp.Features.Inbox;
using GTDApp.Features.Processing;
using GTDApp.Features.Projects;
using GTDApp.Features.Reference;
using GTDApp.Features.SomedayMaybe;
using GTDApp.Features.WeeklyReview;
using GTDApp.Shared;
using GTDApp.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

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

        // Register DbContextFactory for Blazor Server (recommended pattern)
        // This ensures each operation gets a fresh, short-lived DbContext instance
        // See: https://learn.microsoft.com/en-us/aspnet/core/blazor/blazor-ef-core
        //
        // IMPORTANT: AddDbContextFactory automatically registers DbContext as scoped service
        // "for convenience" (per Microsoft docs). This means:
        // - The factory is available for creating new contexts (preferred pattern)
        // - DbContext is still available for migrations and startup operations
        // - We do NOT need a separate AddDbContext call
        // See: https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-6.0/whatsnew#dbcontext-factory-improvements
        services.AddDbContextFactory<GTDDbContext>(options =>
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

            // Log SQL queries to help identify N+1 patterns and missing includes
            options.LogTo(
                message => System.Diagnostics.Debug.WriteLine(message),
                LogLevel.Information,
                DbContextLoggerOptions.DefaultWithLocalTime);
#endif
        });

        // Register FluentValidation validators (auto-discovers all AbstractValidator<T> in assembly)
        services.AddValidatorsFromAssemblyContaining<GTDDbContext>();

        // Register application services
        services.AddSingleton<IInboxParserService, InboxParserService>();
        services.AddScoped<IInboxService, InboxService>();
        services.AddScoped<IProcessingService, ProcessingService>();
        services.AddScoped<IContextService, ContextService>();
        services.AddScoped<IActionService, ActionService>();
        services.AddScoped<IProjectService, ProjectService>();
        services.AddScoped<ISomedayMaybeService, SomedayMaybeService>();
        services.AddScoped<IReferenceService, ReferenceService>();
        services.AddScoped<IWeeklyReviewService, WeeklyReviewService>();

        // Register file storage (singleton - no per-request state)
        services.AddSingleton<IFileStorageService, LocalFileStorageService>();

        // Register attachment service
        services.AddScoped<IAttachmentService, AttachmentService>();

        // Register database seeder (scoped for use in admin pages)
        services.AddScoped<DatabaseSeeder>();

        // Register page header service (scoped per SignalR circuit)
        services.AddScoped<IPageHeaderService, PageHeaderService>();

        return services;
    }
}
