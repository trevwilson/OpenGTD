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
    private static readonly SemaphoreSlim _viteServerLock = new(1, 1);
    private static string? _connectionString;
    private static Process? _viteProcess;
    private static int _vitePort;
    private static int _viteRefCount;

    private WebApplication? _app;
    private string? _apiBaseUrl;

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
    /// </summary>
    public async Task StartAsync()
    {
        var totalSw = Stopwatch.StartNew();
        var phaseSw = Stopwatch.StartNew();

        // Get PostgreSQL connection string from shared container
        var connectionString = await GetConnectionStringAsync();
        Console.WriteLine($"[Fixture] Got connection string: {phaseSw.ElapsedMilliseconds}ms");
        phaseSw.Restart();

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

        Console.WriteLine($"[Fixture] Builder configured: {phaseSw.ElapsedMilliseconds}ms");
        phaseSw.Restart();

        _app = builder.Build();

        Console.WriteLine($"[Fixture] App built: {phaseSw.ElapsedMilliseconds}ms");
        phaseSw.Restart();

        // Apply migrations
        using (var scope = _app.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<GTDDbContext>();
            await dbContext.Database.MigrateAsync();

            // Clear data from previous test runs (container is reused)
            await dbContext.Database.ExecuteSqlRawAsync(@"
                TRUNCATE TABLE ""Attachments"", ""ActionItems"", ""Projects"",
                             ""SomedayMaybeItems"", ""ReferenceItems"", ""InboxItems"",
                             ""Contexts"", ""ReviewLogs"", ""Tags"", ""ReferenceTags"",
                             ""TaskDependencies"" CASCADE");
        }

        Console.WriteLine($"[Fixture] Database migrated and cleared: {phaseSw.ElapsedMilliseconds}ms");
        phaseSw.Restart();

        // For E2E tests, use developer exception page
        _app.UseDeveloperExceptionPage();

        // API endpoints only - frontend served by Vite dev server
        _app.MapApiEndpoints();

        await _app.StartAsync();

        // Get API server address
        var server = _app.Services.GetRequiredService<IServer>();
        var addresses = server.Features.Get<IServerAddressesFeature>()?.Addresses;
        _apiBaseUrl = addresses?.FirstOrDefault() ?? throw new InvalidOperationException("Could not determine API server address");

        Console.WriteLine($"[Fixture] API server started: {phaseSw.ElapsedMilliseconds}ms at {_apiBaseUrl}");
        phaseSw.Restart();

        // Start shared Vite dev server (or get existing one)
        var viteUrl = await EnsureViteServerAsync(_apiBaseUrl);
        Console.WriteLine($"[Fixture] Vite ready: {phaseSw.ElapsedMilliseconds}ms");

        BaseUrl = viteUrl;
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
    /// Server is shared across all test classes via reference counting.
    /// </summary>
    private static async Task<string> EnsureViteServerAsync(string apiUrl)
    {
        await _viteServerLock.WaitAsync();
        try
        {
            _viteRefCount++;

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
                try
                {
                    var response = await httpClient.GetAsync(viteUrl);
                    if (response.IsSuccessStatusCode)
                    {
                        Console.WriteLine($"[Fixture] Vite dev server ready: {sw.ElapsedMilliseconds}ms");
                        return viteUrl;
                    }
                }
                catch
                {
                    // Not ready yet
                }
            }

            throw new InvalidOperationException("Vite dev server failed to start within 30 seconds");
        }
        finally
        {
            _viteServerLock.Release();
        }
    }

    /// <summary>
    /// Decrements Vite server reference count and stops it when no longer needed.
    /// </summary>
    private static async Task ReleaseViteServerAsync()
    {
        await _viteServerLock.WaitAsync();
        try
        {
            _viteRefCount--;
            if (_viteRefCount <= 0 && _viteProcess != null && !_viteProcess.HasExited)
            {
                Console.WriteLine("[Fixture] Stopping Vite dev server");
                _viteProcess.Kill(entireProcessTree: true);
                await _viteProcess.WaitForExitAsync();
                _viteProcess.Dispose();
                _viteProcess = null;
            }
        }
        finally
        {
            _viteServerLock.Release();
        }
    }
}
