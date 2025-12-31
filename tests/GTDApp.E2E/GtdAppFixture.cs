using System.Net;
using System.Net.Sockets;
using GTDApp.Infrastructure;
using GTDApp.Shared.Persistence;
using GTDApp.Web.Components;
using GTDApp.Web.Middleware;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GTDApp.E2E;

/// <summary>
/// Test fixture that starts a real Kestrel server for E2E testing with Playwright.
/// Uses an isolated SQLite database file for test isolation.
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
        var port = GetRandomAvailablePort();
        var builder = WebApplication.CreateBuilder();

        // Configure to use a specific port
        builder.WebHost.UseUrls($"http://127.0.0.1:{port}");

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

        // Reduce logging noise
        builder.Logging.SetMinimumLevel(LogLevel.Warning);

        _app = builder.Build();

        // Apply migrations
        using (var scope = _app.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<GTDDbContext>();
            await dbContext.Database.MigrateAsync();
        }

        // Configure middleware (matching Program.cs)
        _app.UseMiddleware<GlobalExceptionHandlerMiddleware>();
        _app.UseStaticFiles();
        _app.UseAntiforgery();
        _app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode();

        await _app.StartAsync();

        BaseUrl = $"http://127.0.0.1:{port}";
    }

    /// <summary>
    /// Stops the application server.
    /// </summary>
    public async Task StopAsync()
    {
        if (_app != null)
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
            _app = null;
        }

        // Clean up test database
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
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
    }

    private static int GetRandomAvailablePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }
}
