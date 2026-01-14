using OpenGTD.Features.Attachments;
using OpenGTD.Shared.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.AspNetCore.Authentication;

namespace OpenGTD.IntegrationTests;

/// <summary>
/// Custom WebApplicationFactory that uses the real application bootstrap
/// with a real PostgreSQL database via Testcontainers for production parity.
/// </summary>
public class OpenGTDWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;

    public OpenGTDWebApplicationFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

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

            // Use the provided PostgreSQL connection string
            services.AddDbContextFactory<GTDDbContext>(options =>
                options.UseNpgsql(_connectionString));

            // Swap file storage for a test stub (avoids filesystem operations)
            services.RemoveAll<IFileStorageService>();
            services.AddSingleton<IFileStorageService, NullFileStorageService>();

            // Use fake Auth provider
            services.AddAuthentication(defaultScheme: "TestScheme")
                    .AddScheme<AuthenticationSchemeOptions, FakeAuthHandler>(
                        "TestScheme", options => { });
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
        context.Database.Migrate();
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
