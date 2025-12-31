using FluentValidation;
using GTDApp.Features.Actions;
using GTDApp.Features.Attachments;
using GTDApp.Features.Contexts;
using GTDApp.Features.Inbox;
using GTDApp.Features.Processing;
using GTDApp.Features.Projects;
using GTDApp.Features.Reference;
using GTDApp.Features.SomedayMaybe;
using GTDApp.Features.WeeklyReview;
using GTDApp.Shared.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace GTDApp.Tests.Integration;

/// <summary>
/// Base class for integration tests that use real services wired via DI.
/// Uses SQLite in-memory database with shared cache so multiple DbContext
/// instances share the same database within a test.
/// </summary>
public abstract class IntegrationTestBase : IDisposable
{
    protected readonly IServiceProvider Services;
    protected readonly string DatabaseName;

    // Keep connection alive to prevent in-memory DB from being destroyed
    private readonly SqliteConnection _keepAliveConnection;

    protected IntegrationTestBase()
    {
        DatabaseName = Guid.NewGuid().ToString();
        var connectionString = $"DataSource={DatabaseName};Mode=Memory;Cache=Shared";

        // Open and hold a connection to keep the in-memory database alive
        _keepAliveConnection = new SqliteConnection(connectionString);
        _keepAliveConnection.Open();

        var services = new ServiceCollection();

        // Register DbContextFactory with SQLite in-memory
        services.AddDbContextFactory<GTDDbContext>(options =>
            options.UseSqlite(connectionString));

        // Register NullLogger for all ILogger<T> requests
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));

        // Register FluentValidation validators
        services.AddValidatorsFromAssemblyContaining<GTDDbContext>();

        // Register real services (same as DependencyInjection.cs)
        services.AddSingleton<IInboxParserService, InboxParserService>();
        services.AddScoped<IInboxService, InboxService>();
        services.AddScoped<IProcessingService, ProcessingService>();
        services.AddScoped<IContextService, ContextService>();
        services.AddScoped<IActionService, ActionService>();
        services.AddScoped<IProjectService, ProjectService>();
        services.AddScoped<ISomedayMaybeService, SomedayMaybeService>();
        services.AddScoped<IReferenceService, ReferenceService>();
        services.AddScoped<IWeeklyReviewService, WeeklyReviewService>();

        // File storage uses a test-friendly stub (avoids filesystem operations)
        services.AddSingleton<IFileStorageService, NullFileStorageService>();
        services.AddScoped<IAttachmentService, AttachmentService>();

        Services = services.BuildServiceProvider();

        // Create database schema
        using var context = Services.GetRequiredService<IDbContextFactory<GTDDbContext>>()
            .CreateDbContext();
        context.Database.EnsureCreated();

        // Clear seed data so tests start with an empty database
        ClearSeedData(context);
    }

    /// <summary>
    /// Clears any seed data that was added by HasData() in entity configurations.
    /// </summary>
    private static void ClearSeedData(GTDDbContext context)
    {
        context.Contexts.RemoveRange(context.Contexts);
        context.SaveChanges();
    }

    /// <summary>
    /// Gets a fresh DbContext for verification queries.
    /// Use this in Assert blocks to verify database state independently.
    /// </summary>
    protected GTDDbContext CreateAssertContext()
    {
        return Services.GetRequiredService<IDbContextFactory<GTDDbContext>>()
            .CreateDbContext();
    }

    public void Dispose()
    {
        if (Services is IDisposable disposable)
        {
            disposable.Dispose();
        }

        _keepAliveConnection.Close();
        _keepAliveConnection.Dispose();

        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// Stub file storage service that does nothing.
/// Used in integration tests to avoid filesystem dependencies.
/// </summary>
internal class NullFileStorageService : IFileStorageService
{
    public Task<string> SaveFileAsync(Stream content, string fileName, string mimeType)
        => Task.FromResult($"test-files/{Guid.NewGuid()}/{fileName}");

    public Task<Stream?> GetFileAsync(string storagePath)
        => Task.FromResult<Stream?>(null);

    public Task<bool> DeleteFileAsync(string storagePath)
        => Task.FromResult(true);

    public Task<bool> ExistsAsync(string storagePath)
        => Task.FromResult(false);

    public string GetFullPath(string storagePath)
        => $"/test-storage/{storagePath}";
}
