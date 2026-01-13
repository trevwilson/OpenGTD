using System.Diagnostics;
using OpenGTD.Infrastructure;
using OpenGTD.Shared.Persistence;
using OpenGTD.Web;
using OpenGTD.Web.Middleware;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Npgsql;
using Testcontainers.PostgreSql;

namespace OpenGTD.E2E;

/// <summary>
/// Test fixture that starts a real Kestrel server for E2E testing with Playwright.
/// Serves the React SPA frontend and .NET API backend for end-to-end tests.
/// Uses Testcontainers PostgreSQL for database isolation.
/// </summary>
public class GtdAppFixture : IAsyncDisposable
{
    private static PostgreSqlContainer? _sharedContainer;
    private static readonly SemaphoreSlim _containerLock = new(1, 1);
    private static string? _connectionString;

    private WebApplication? _app;

    /// <summary>
    /// The base URL where the test server is running (e.g., "http://localhost:5123").
    /// </summary>
    public string BaseUrl { get; private set; } = string.Empty;

    /// <summary>
    /// Gets or creates the shared PostgreSQL container.
    /// Container is reused across all test classes for performance.
    /// </summary>
    private static async Task<string> GetConnectionStringAsync()
    {
        if (_connectionString != null)
            return _connectionString;

        await _containerLock.WaitAsync();
        try
        {
            if (_sharedContainer is null)
            {
                Console.WriteLine("[Fixture] Starting PostgreSQL container...");
                var sw = Stopwatch.StartNew();

                _sharedContainer = new PostgreSqlBuilder("postgres:16-alpine")
                    .WithReuse(true)
                    .Build();
                await _sharedContainer.StartAsync();

                // Add Include Error Detail for better diagnostics
                var builder = new NpgsqlConnectionStringBuilder(_sharedContainer.GetConnectionString())
                {
                    IncludeErrorDetail = true
                };
                _connectionString = builder.ConnectionString;

                // Clear any stale pooled connections from previous test runs
                NpgsqlConnection.ClearAllPools();

                Console.WriteLine($"[Fixture] PostgreSQL container started: {sw.ElapsedMilliseconds}ms");
            }
            return _connectionString!;
        }
        finally
        {
            _containerLock.Release();
        }
    }

    /// <summary>
    /// Starts the application server. Call this before running tests.
    /// </summary>
    public async Task StartAsync()
    {
        var totalSw = Stopwatch.StartNew();
        var phaseSw = Stopwatch.StartNew();

        // Get PostgreSQL connection string from shared container
        var connectionString = await GetConnectionStringAsync();
        Console.WriteLine($"[Fixture] Got connection string: {phaseSw.ElapsedMilliseconds}ms");
        phaseSw.Restart();

        // Find the React build directory
        var reactBuildDir = FindReactBuildDirectory();

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Development"
        });

        // Use port 0 to let the OS assign an available port - avoids race conditions in parallel tests
        builder.WebHost.UseUrls("http://127.0.0.1:0");

        // Override connection string to use test database
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = connectionString
        });

        // Use the real infrastructure registration (includes all services)
        builder.Services.AddInfrastructure(builder.Configuration);

        // Reduce logging noise in tests
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.Logging.AddConsole();

        Console.WriteLine($"[Fixture] Builder configured: {phaseSw.ElapsedMilliseconds}ms");
        phaseSw.Restart();

        _app = builder.Build();

        Console.WriteLine($"[Fixture] App built: {phaseSw.ElapsedMilliseconds}ms");
        phaseSw.Restart();

        // Apply migrations (required for PostgreSQL, unlike EnsureCreated for SQLite)
        using (var scope = _app.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<GTDDbContext>();
            await dbContext.Database.MigrateAsync();

            // Clear data from previous test runs (container is reused with --reuse)
            await dbContext.Database.ExecuteSqlRawAsync(@"
                TRUNCATE TABLE ""Attachments"", ""ActionItems"", ""Projects"",
                             ""SomedayMaybeItems"", ""ReferenceItems"", ""InboxItems"",
                             ""Contexts"", ""ReviewLogs"", ""Tags"", ""ReferenceTags"",
                             ""TaskDependencies"" CASCADE");
        }

        Console.WriteLine($"[Fixture] Database migrated and cleared: {phaseSw.ElapsedMilliseconds}ms");
        phaseSw.Restart();

        // For E2E tests, use developer exception page to see actual errors (don't use GlobalExceptionHandler)
        _app.UseDeveloperExceptionPage();

        // Serve static files from React build directory
        _app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(reactBuildDir)
        });

        // Map API endpoints
        _app.MapApiEndpoints();

        // SPA fallback - serve index.html for all non-API routes
        _app.MapFallbackToFile("index.html", new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(reactBuildDir)
        });

        await _app.StartAsync();

        Console.WriteLine($"[Fixture] App started: {phaseSw.ElapsedMilliseconds}ms");
        phaseSw.Restart();

        // Discover the actual port assigned by the OS
        var server = _app.Services.GetRequiredService<IServer>();
        var addresses = server.Features.Get<IServerAddressesFeature>()?.Addresses;
        BaseUrl = addresses?.FirstOrDefault() ?? throw new InvalidOperationException("Could not determine server address");

        Console.WriteLine($"[Fixture] Total StartAsync: {totalSw.ElapsedMilliseconds}ms, BaseUrl: {BaseUrl}");
    }

    /// <summary>
    /// Stops the application server.
    /// </summary>
    public async Task StopAsync()
    {
        var sw = Stopwatch.StartNew();

        if (_app != null)
        {
            // Use a short timeout as safety net
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            try
            {
                await _app.StopAsync(cts.Token);
                Console.WriteLine($"[Fixture] App stopped: {sw.ElapsedMilliseconds}ms");
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine($"[Fixture] App stop timed out after {sw.ElapsedMilliseconds}ms, forcing dispose");
            }

            sw.Restart();
            await _app.DisposeAsync();
            Console.WriteLine($"[Fixture] App disposed: {sw.ElapsedMilliseconds}ms");
            _app = null;
        }

        // Note: We don't stop the container here - it's shared across test classes
        // and reused with --reuse flag for performance
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Finds the React build directory (frontend/dist) by walking up from the current directory.
    /// </summary>
    private static string FindReactBuildDirectory()
    {
        // Start from the test assembly location
        var dir = AppContext.BaseDirectory;

        // Walk up looking for the frontend/dist directory
        while (dir != null)
        {
            var distPath = Path.Combine(dir, "frontend", "dist");
            if (Directory.Exists(distPath) && File.Exists(Path.Combine(distPath, "index.html")))
            {
                return distPath;
            }

            dir = Directory.GetParent(dir)?.FullName;
        }

        throw new InvalidOperationException(
            "Could not find frontend/dist directory. " +
            "Make sure to run 'npm run build' in the frontend directory before running E2E tests. " +
            $"Started from: {AppContext.BaseDirectory}");
    }
}
