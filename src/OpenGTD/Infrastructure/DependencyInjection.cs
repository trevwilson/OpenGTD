using FluentValidation;
using OpenGTD.Features.Actions;
using OpenGTD.Features.Admin;
using OpenGTD.Features.Attachments;
using OpenGTD.Features.Auth;
using OpenGTD.Features.Contexts;
using OpenGTD.Features.Inbox;
using OpenGTD.Features.Processing;
using OpenGTD.Features.Projects;
using OpenGTD.Features.Recurrence;
using OpenGTD.Features.Reference;
using OpenGTD.Features.SomedayMaybe;
using OpenGTD.Features.WeeklyReview;
using OpenGTD.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace OpenGTD.Infrastructure;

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
        // Get connection string from configuration
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Host=localhost;Database=gtdapp;Username=gtdapp;Password=gtdapp_dev";

        // Register DbContext as scoped (one per request) - standard pattern for web APIs.
        // Services receive the same DbContext instance within a request scope.
        // AddDbContextFactory also registers DbContext as scoped automatically.
        services.AddDbContextFactory<GTDDbContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsqlOptions =>
            {
                npgsqlOptions.MigrationsAssembly(typeof(GTDDbContext).Assembly.FullName);
                // Retry transient failures (connection drops, timeouts) - standard for cloud deployments
                npgsqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
                // Longer command timeout for cloud databases with cold starts
                npgsqlOptions.CommandTimeout(120);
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
        services.AddScoped<IRecurrenceService, RecurrenceService>();

        // Register file storage (singleton - no per-request state)
        services.AddSingleton<IFileStorageService, LocalFileStorageService>();

        // Register attachment service
        services.AddScoped<IAttachmentService, AttachmentService>();

        // Register database seeder (scoped for use in admin pages)
        services.AddScoped<DatabaseSeeder>();

        // Register auth services
        services.AddScoped<IPowerSyncTokenService, PowerSyncTokenService>();

        return services;
    }
}
