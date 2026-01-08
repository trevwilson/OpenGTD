using GTDApp.Features.Attachments;
using GTDApp.Shared.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GTDApp.Tests.Integration;

/// <summary>
/// Custom WebApplicationFactory that uses the real application bootstrap
/// but swaps the database for in-memory SQLite and uses test-friendly stubs
/// where needed.
/// </summary>
public class GTDAppWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = Guid.NewGuid().ToString();
    private SqliteConnection? _keepAliveConnection;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove ALL DbContext-related registrations to avoid provider conflicts
            var dbContextDescriptors = services
                .Where(d => d.ServiceType == typeof(DbContextOptions<GTDDbContext>) ||
                            d.ServiceType == typeof(IDbContextFactory<GTDDbContext>) ||
                            d.ServiceType == typeof(GTDDbContext) ||
                            d.ServiceType.FullName?.Contains("EntityFrameworkCore") == true)
                .ToList();
            foreach (var descriptor in dbContextDescriptors)
            {
                services.Remove(descriptor);
            }

            // Set up in-memory SQLite with shared cache
            var connectionString = $"DataSource={_databaseName};Mode=Memory;Cache=Shared";

            // Keep a connection alive to prevent the in-memory DB from being destroyed
            _keepAliveConnection = new SqliteConnection(connectionString);
            _keepAliveConnection.Open();

            services.AddDbContextFactory<GTDDbContext>(options =>
                options.UseSqlite(connectionString));

            // Swap file storage for a test stub (avoids filesystem operations)
            services.RemoveAll<IFileStorageService>();
            services.AddSingleton<IFileStorageService, NullFileStorageService>();
        });
    }

    /// <summary>
    /// Creates the database schema. Call this after creating the factory.
    /// </summary>
    public void EnsureDatabaseCreated()
    {
        using var scope = Services.CreateScope();
        var contextFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<GTDDbContext>>();
        using var context = contextFactory.CreateDbContext();
        context.Database.EnsureCreated();

        // Clear seed data so tests start with an empty database
        ClearSeedData(context);
    }

    private static void ClearSeedData(GTDDbContext context)
    {
        context.Contexts.RemoveRange(context.Contexts);
        context.SaveChanges();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _keepAliveConnection?.Close();
            _keepAliveConnection?.Dispose();
        }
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
