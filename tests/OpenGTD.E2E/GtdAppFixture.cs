using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;
using Npgsql;
using OpenGTD.Infrastructure;
using OpenGTD.Shared.Persistence;
using OpenGTD.Web;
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
    private static readonly SemaphoreSlim _migrationLock = new(1, 1);
    private static readonly SemaphoreSlim _viteServerLock = new(1, 1);
    private static readonly SemaphoreSlim _apiServerLock = new(1, 1);
    private static string? _connectionString;
    private static bool _migrationApplied;
    private static Process? _viteProcess;
    private static int _vitePort;
    private static WebApplication? _sharedApp;
    private static string? _sharedApiUrl;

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
    /// Uses Vite dev server for frontend (~200ms startup vs 18s build).
    /// API server is shared across tests to ensure Vite proxy stays valid.
    /// </summary>
    public async Task StartAsync()
    {
        var totalSw = Stopwatch.StartNew();
        var phaseSw = Stopwatch.StartNew();

        // Get PostgreSQL connection string from shared container
        var connectionString = await GetConnectionStringAsync();
        Console.WriteLine($"[Fixture] Got connection string: {phaseSw.ElapsedMilliseconds}ms");
        phaseSw.Restart();

        // Ensure shared API server is running
        var apiBaseUrl = await EnsureApiServerAsync(connectionString);
        Console.WriteLine($"[Fixture] API server ready: {phaseSw.ElapsedMilliseconds}ms at {apiBaseUrl}");
        phaseSw.Restart();

        // Clear data for this test (synchronized across parallel test classes)
        await ClearDatabaseAsync();
        Console.WriteLine($"[Fixture] Database cleared: {phaseSw.ElapsedMilliseconds}ms");
        phaseSw.Restart();

        // Start shared Vite dev server (or get existing one)
        var viteUrl = await EnsureViteServerAsync(apiBaseUrl);
        Console.WriteLine($"[Fixture] Vite ready: {phaseSw.ElapsedMilliseconds}ms");

        BaseUrl = viteUrl;
        Console.WriteLine($"[Fixture] Total StartAsync: {totalSw.ElapsedMilliseconds}ms, BaseUrl: {BaseUrl}");
    }

    /// <summary>
    /// Ensures the shared API server is running. Creates it on first call, reuses thereafter.
    /// </summary>
    private static async Task<string> EnsureApiServerAsync(string connectionString)
    {
        if (_sharedApiUrl != null && _sharedApp != null)
        {
            return _sharedApiUrl;
        }

        await _apiServerLock.WaitAsync();
        try
        {
            // Double-check after acquiring lock
            if (_sharedApiUrl != null && _sharedApp != null)
            {
                return _sharedApiUrl;
            }

            Console.WriteLine("[Fixture] Starting shared API server...");

            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                EnvironmentName = "Development"
            });

            // Use port 0 to let the OS assign an available port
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

            // Build into local variable - only assign to static after full success
            var app = builder.Build();
            try
            {
                // Apply migrations once
                await _migrationLock.WaitAsync();
                try
                {
                    if (!_migrationApplied)
                    {
                        using var scope = app.Services.CreateScope();
                        var dbContext = scope.ServiceProvider.GetRequiredService<GTDDbContext>();
                        await dbContext.Database.MigrateAsync();
                        _migrationApplied = true;
                    }
                }
                finally
                {
                    _migrationLock.Release();
                }

                // For E2E tests, use developer exception page
                app.UseDeveloperExceptionPage();

                // API endpoints only - frontend served by Vite dev server
                app.MapApiEndpoints();

                await app.StartAsync();

                // Get API server address
                var server = app.Services.GetRequiredService<IServer>();
                var addresses = server.Features.Get<IServerAddressesFeature>()?.Addresses;
                var apiUrl = addresses?.FirstOrDefault()
                    ?? throw new InvalidOperationException("Could not determine API server address");

                // All steps succeeded - assign to static fields
                _sharedApp = app;
                _sharedApiUrl = apiUrl;

                return apiUrl;
            }
            catch
            {
                // Dispose partially-initialized app on failure
                await app.DisposeAsync();
                throw;
            }
        }
        finally
        {
            _apiServerLock.Release();
        }
    }

    /// <summary>
    /// Clears all data from the database for test isolation.
    /// Dynamically gets all table names from EF Core model to avoid forgetting new tables.
    /// </summary>
    private static async Task ClearDatabaseAsync()
    {
        if (_sharedApp == null)
            throw new InvalidOperationException("API server not started");

        await _migrationLock.WaitAsync();
        try
        {
            using var scope = _sharedApp.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<GTDDbContext>();

            // Get all schema-qualified table names from EF Core model (excludes __EFMigrationsHistory)
            var tableNames = dbContext.Model.GetEntityTypes()
                .Select(e => (Schema: e.GetSchema(), Table: e.GetTableName()))
                .Where(t => t.Table != null)
                .Distinct()
                .Select(t => string.IsNullOrEmpty(t.Schema)
                    ? $"\"{t.Table}\""
                    : $"\"{t.Schema}\".\"{t.Table}\"");

            var sql = $"TRUNCATE TABLE {string.Join(", ", tableNames)} CASCADE";
            await dbContext.Database.ExecuteSqlRawAsync(sql);
        }
        finally
        {
            _migrationLock.Release();
        }
    }

    /// <summary>
    /// IAsyncDisposable implementation - no-op since all resources are shared.
    /// Shared resources (API server, Vite, DB container) are cleaned up when the test process exits.
    /// </summary>
    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Finds the frontend directory by walking up from the current directory.
    /// </summary>
    private static string FindFrontendDirectory()
    {
        var dir = AppContext.BaseDirectory;

        while (dir != null)
        {
            var frontendPath = Path.Combine(dir, "frontend");
            if (Directory.Exists(frontendPath) && File.Exists(Path.Combine(frontendPath, "package.json")))
            {
                return frontendPath;
            }

            dir = Directory.GetParent(dir)?.FullName;
        }

        throw new InvalidOperationException(
            "Could not find frontend directory. " +
            $"Started from: {AppContext.BaseDirectory}");
    }

    /// <summary>
    /// Starts or reuses the shared Vite dev server for E2E testing.
    /// Much faster than building (~200ms vs ~18s).
    /// Server is shared across all test classes.
    /// </summary>
    private static async Task<string> EnsureViteServerAsync(string apiUrl)
    {
        await _viteServerLock.WaitAsync();
        try
        {
            if (_viteProcess != null && !_viteProcess.HasExited)
            {
                Console.WriteLine($"[Fixture] Reusing Vite dev server on port {_vitePort}");
                return $"http://localhost:{_vitePort}";
            }

            var frontendDir = FindFrontendDirectory();

            // Find an available port
            var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            listener.Start();
            _vitePort = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();

            Console.WriteLine($"[Fixture] Starting Vite dev server on port {_vitePort}, proxying /api to {apiUrl}");
            var sw = Stopwatch.StartNew();

            var psi = new ProcessStartInfo
            {
                FileName = "npx",
                Arguments = $"vite --port {_vitePort} --strictPort",
                WorkingDirectory = frontendDir,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            psi.Environment["VITE_SKIP_AUTH"] = "true";
            psi.Environment["VITE_API_URL"] = apiUrl;

            _viteProcess = Process.Start(psi)
                ?? throw new InvalidOperationException("Failed to start Vite dev server");

            // Wait for Vite to be ready by polling the URL
            var viteUrl = $"http://localhost:{_vitePort}";
            using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(1) };

            for (var i = 0; i < 30; i++) // Max 30 seconds
            {
                await Task.Delay(100);

                // Fail fast if Vite process crashed
                if (_viteProcess.HasExited)
                {
                    throw new InvalidOperationException(
                        $"Vite dev server exited unexpectedly with code {_viteProcess.ExitCode}");
                }

                try
                {
                    var response = await httpClient.GetAsync(viteUrl);
                    if (response.IsSuccessStatusCode)
                    {
                        Console.WriteLine($"[Fixture] Vite HTTP ready: {sw.ElapsedMilliseconds}ms");
                        break;
                    }
                }
                catch
                {
                    // Not ready yet
                }

                if (i == 29)
                    throw new InvalidOperationException("Vite dev server failed to start within 30 seconds");
            }

            // Warmup: Load the React app fully before tests start
            // This ensures WASM, modules, and app initialization are complete
            Console.WriteLine("[Fixture] Warming up React app...");
            sw.Restart();

            // Use try/finally for proper disposal - Playwright types use IDisposable, not IAsyncDisposable
            IPlaywright? playwright = null;
            IBrowser? browser = null;
            IPage? page = null;
            try
            {
                playwright = await Playwright.CreateAsync();
                browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
                page = await browser.NewPageAsync();

                // Navigate to inbox page (simple, always available)
                await page.GotoAsync($"{viteUrl}/#/inbox?e2e=true", new() { Timeout = 30000 });

                // Wait for page content to be visible (indicates React app is ready)
                await page.WaitForSelectorAsync(".ir-page-title", new() { Timeout = 30000 });

                Console.WriteLine($"[Fixture] React app warmed up: {sw.ElapsedMilliseconds}ms");
            }
            finally
            {
                if (page != null) await page.CloseAsync();
                if (browser != null) await browser.CloseAsync();
                playwright?.Dispose();
            }

            return viteUrl;
        }
        finally
        {
            _viteServerLock.Release();
        }
    }

}
