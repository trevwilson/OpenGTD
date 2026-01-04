using System.Diagnostics;
using GTDApp.Infrastructure;
using GTDApp.Shared.Persistence;
using GTDApp.Web.Components;
using GTDApp.Web.Middleware;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GTDApp.E2E;

/// <summary>
/// Test fixture that starts a real Kestrel server for E2E testing with Playwright.
/// Directly bootstraps the app similar to Program.cs but with test-specific configuration.
/// </summary>
public class GtdAppFixture : IAsyncDisposable
{
    private readonly string _testDatabasePath;
    private WebApplication? _app;

    public GtdAppFixture()
    {
        // Each fixture instance gets its own database file for isolation
        _testDatabasePath = Path.Combine(Path.GetTempPath(), $"gtdapp_e2e_{Guid.NewGuid()}.db");
    }

    /// <summary>
    /// The base URL where the test server is running (e.g., "http://localhost:5123").
    /// </summary>
    public string BaseUrl { get; private set; } = string.Empty;

    /// <summary>
    /// Starts the application server. Call this before running tests.
    /// </summary>
    public async Task StartAsync()
    {
        var totalSw = Stopwatch.StartNew();
        var phaseSw = Stopwatch.StartNew();

        // Find paths - we need the source directory for wwwroot static files
        var gtdAppProjectDir = FindGtdAppProjectDirectory();
        var gtdAppAssembly = typeof(App).Assembly;

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            // ApplicationName must match the assembly name for Blazor to find its resources
            ApplicationName = gtdAppAssembly.GetName().Name,
            // ContentRootPath for static files and configuration
            ContentRootPath = gtdAppProjectDir,
            // WebRootPath for wwwroot static files (CSS, JS, images)
            WebRootPath = Path.Combine(gtdAppProjectDir, "wwwroot"),
            // Disable hosted services to avoid background tasks interfering with tests
            EnvironmentName = "Development"
        });

        // Use port 0 to let the OS assign an available port - avoids race conditions in parallel tests
        builder.WebHost.UseUrls("http://127.0.0.1:0");

        // Override connection string to use test database
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = $"Data Source={_testDatabasePath}"
        });

        // Add Blazor services (matching Program.cs)
        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents();

        builder.Services.AddSignalR(options =>
        {
            options.MaximumReceiveMessageSize = 10 * 1024 * 1024;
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

        // Create database schema directly (faster than running migrations for tests)
        using (var scope = _app.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<GTDDbContext>();
            await dbContext.Database.EnsureCreatedAsync();
        }

        Console.WriteLine($"[Fixture] Database created: {phaseSw.ElapsedMilliseconds}ms");
        phaseSw.Restart();

        // Configure middleware (matching Program.cs)
        _app.UseMiddleware<GlobalExceptionHandlerMiddleware>();
        _app.UseStaticFiles();
        _app.UseAntiforgery();
        _app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode();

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
            // Use a short timeout as safety net - normally Page.CloseAsync() drops
            // the SignalR connection cleanly, but if something goes wrong we don't
            // want to wait the default 30s for graceful shutdown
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

        // Clean up test database
        sw.Restart();
        if (File.Exists(_testDatabasePath))
        {
            try
            {
                File.Delete(_testDatabasePath);
            }
            catch
            {
                // Best effort cleanup
            }
        }
        Console.WriteLine($"[Fixture] DB cleanup: {sw.ElapsedMilliseconds}ms");
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Finds the GTDApp project directory by walking up from the current directory.
    /// </summary>
    private static string FindGtdAppProjectDirectory()
    {
        // Start from the test assembly location
        var dir = AppContext.BaseDirectory;

        // Walk up looking for the src/GTDApp directory
        while (dir != null)
        {
            var gtdAppPath = Path.Combine(dir, "src", "GTDApp");
            if (Directory.Exists(gtdAppPath) && File.Exists(Path.Combine(gtdAppPath, "GTDApp.csproj")))
            {
                return gtdAppPath;
            }

            dir = Directory.GetParent(dir)?.FullName;
        }

        throw new InvalidOperationException(
            "Could not find src/GTDApp directory. " +
            $"Started from: {AppContext.BaseDirectory}");
    }
}
