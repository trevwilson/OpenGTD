using GTDApp.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace GTDApp.Tests.Integration;

/// <summary>
/// Base class for integration tests that use real services wired via DI.
/// Uses WebApplicationFactory to bootstrap the real application, ensuring
/// DI registrations match production exactly. Only the database and file
/// storage are swapped for test-friendly implementations.
/// Uses Testcontainers for real PostgreSQL database in tests.
///
/// Container and migrations are shared across all tests for performance.
/// Tests should use unique identifiers for their data to avoid conflicts.
/// </summary>
public abstract class IntegrationTestBase : IAsyncDisposable
{
    private static PostgreSqlContainer? _sharedContainer;
    private static readonly SemaphoreSlim _containerLock = new(1, 1);
    private static bool _databaseInitialized;

    private GTDAppWebApplicationFactory _factory = null!;
    private IServiceScope _scope = null!;

    /// <summary>
    /// Scoped service provider for resolving services.
    /// Scoped services (like IInboxService) must be resolved from a scope,
    /// not from the root provider.
    /// </summary>
    protected IServiceProvider Services { get; private set; } = null!;

    /// <summary>
    /// Gets or creates the shared PostgreSQL container and applies migrations once.
    /// Container is reused across test runs for faster iteration.
    /// </summary>
    private static async Task<string> GetConnectionStringAsync()
    {
        await _containerLock.WaitAsync();
        try
        {
            if (_sharedContainer is null)
            {
                _sharedContainer = new PostgreSqlBuilder("postgres:16-alpine")
                    .WithReuse(true)
                    .Build();
                await _sharedContainer.StartAsync();
            }
            return _sharedContainer.GetConnectionString();
        }
        finally
        {
            _containerLock.Release();
        }
    }

    [Before(Test)]
    public async Task SetUp()
    {
        var connectionString = await GetConnectionStringAsync();

        _factory = new GTDAppWebApplicationFactory(connectionString);

        // Initialize database once: apply migrations and clear any leftover data
        if (!_databaseInitialized)
        {
            await _containerLock.WaitAsync();
            try
            {
                if (!_databaseInitialized)
                {
                    _factory.EnsureDatabaseCreated();

                    // Clear ALL data from previous test runs (container is reused)
                    await ClearDatabaseAsync();

                    _databaseInitialized = true;
                }
            }
            finally
            {
                _containerLock.Release();
            }
        }

        // Create a scope for resolving scoped services
        // This matches how services are resolved in production (per-request scope)
        _scope = _factory.Services.CreateScope();
        Services = _scope.ServiceProvider;
    }

    /// <summary>
    /// Clears all data from the database to ensure test isolation.
    /// </summary>
    private async Task ClearDatabaseAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var contextFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<GTDDbContext>>();
        await using var context = contextFactory.CreateDbContext();
        await context.Database.ExecuteSqlRawAsync(@"
            TRUNCATE TABLE ""Attachments"", ""ActionItems"", ""Projects"",
                         ""SomedayMaybeItems"", ""ReferenceItems"", ""InboxItems"",
                         ""Contexts"", ""ReviewLogs"" CASCADE");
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

    [After(Test)]
    public async Task TearDown()
    {
        _scope.Dispose();
        await _factory.DisposeAsync();
        // Note: Container is NOT disposed - it's reused across tests
    }

    public async ValueTask DisposeAsync()
    {
        _scope?.Dispose();
        if (_factory != null)
        {
            await _factory.DisposeAsync();
        }
        GC.SuppressFinalize(this);
    }
}
