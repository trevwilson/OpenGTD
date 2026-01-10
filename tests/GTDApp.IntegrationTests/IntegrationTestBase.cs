using System.Collections.Concurrent;
using GTDApp.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Testcontainers.PostgreSql;

namespace GTDApp.IntegrationTests;

/// <summary>
/// Base class for integration tests that use real services wired via DI.
/// Uses WebApplicationFactory to bootstrap the real application, ensuring
/// DI registrations match production exactly.
///
/// Isolation strategy:
/// - Each test CLASS gets its own database (parallel between classes)
/// - Tests WITHIN a class run sequentially and truncate data before each test
/// - This matches WebApplicationFactory's architecture where HTTP requests
///   create their own DbContext instances
/// </summary>
[NotInParallel(Order = 1)]  // Tests in same class run sequentially
public abstract class IntegrationTestBase : IAsyncDisposable
{
    private static PostgreSqlContainer? _sharedContainer;
    private static readonly SemaphoreSlim _containerLock = new(1, 1);
    private static readonly ConcurrentDictionary<string, bool> _initializedDatabases = new();

    private GTDAppWebApplicationFactory _factory = null!;
    private IServiceScope _scope = null!;
    private string _databaseName = null!;
    private string _connectionString = null!;

    /// <summary>
    /// Scoped service provider for resolving services.
    /// </summary>
    protected IServiceProvider Services { get; private set; } = null!;

    /// <summary>
    /// HTTP client for testing API endpoints.
    /// Uses the test server, no actual network calls.
    /// </summary>
    protected HttpClient Client { get; private set; } = null!;

    /// <summary>
    /// Gets or creates the shared PostgreSQL container.
    /// </summary>
    private static async Task<PostgreSqlContainer> GetContainerAsync()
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
            return _sharedContainer;
        }
        finally
        {
            _containerLock.Release();
        }
    }

    /// <summary>
    /// Gets a connection string for a test-class-specific database.
    /// Each test class gets its own database for isolation.
    /// </summary>
    private async Task<string> GetConnectionStringAsync()
    {
        var container = await GetContainerAsync();
        var baseConnectionString = container.GetConnectionString();

        // Use test class name as database name for isolation between test classes
        _databaseName = $"test_{GetType().Name.ToLowerInvariant()}";

        var builder = new NpgsqlConnectionStringBuilder(baseConnectionString)
        {
            Database = _databaseName,
            IncludeErrorDetail = true
        };

        return builder.ConnectionString;
    }

    /// <summary>
    /// Ensures the test database exists.
    /// </summary>
    private async Task EnsureDatabaseExistsAsync()
    {
        if (_initializedDatabases.ContainsKey(_databaseName))
            return;

        var container = await GetContainerAsync();
        var adminConnectionString = container.GetConnectionString();

        await using var adminConnection = new NpgsqlConnection(adminConnectionString);
        await adminConnection.OpenAsync();

        await using var cmd = new NpgsqlCommand(
            $"SELECT EXISTS(SELECT 1 FROM pg_database WHERE datname = '{_databaseName}')",
            adminConnection);
        var dbExists = (bool)(await cmd.ExecuteScalarAsync() ?? false);

        if (!dbExists)
        {
            await using var createCmd = new NpgsqlCommand(
                $"CREATE DATABASE \"{_databaseName}\"",
                adminConnection);
            await createCmd.ExecuteNonQueryAsync();
        }

        _initializedDatabases.TryAdd(_databaseName, true);
    }

    /// <summary>
    /// Truncates all application tables to ensure test isolation.
    /// </summary>
    private async Task TruncateAllTablesAsync()
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        // Use explicit table names for reliability
        await using var cmd = new NpgsqlCommand(@"
            TRUNCATE TABLE ""Attachments"", ""TaskDependencies"", ""ReferenceTags"",
                         ""ActionItems"", ""Projects"", ""SomedayMaybeItems"",
                         ""ReferenceItems"", ""InboxItems"", ""Contexts"",
                         ""Tags"", ""ReviewLogs"" CASCADE", connection);

        await cmd.ExecuteNonQueryAsync();
    }

    [Before(Test)]
    public async Task SetUp()
    {
        _connectionString = await GetConnectionStringAsync();
        await EnsureDatabaseExistsAsync();

        _factory = new GTDAppWebApplicationFactory(_connectionString);
        _factory.EnsureDatabaseCreated();

        // Truncate all data before each test for isolation
        await TruncateAllTablesAsync();

        // Create scope and client
        _scope = _factory.Services.CreateScope();
        Services = _scope.ServiceProvider;
        Client = _factory.CreateClient();
    }

    /// <summary>
    /// Gets a fresh DbContext for verification queries.
    /// </summary>
    protected GTDDbContext CreateAssertContext()
    {
        return Services.GetRequiredService<IDbContextFactory<GTDDbContext>>()
            .CreateDbContext();
    }

    [After(Test)]
    public async Task TearDown()
    {
        Client.Dispose();
        _scope.Dispose();
        await _factory.DisposeAsync();
    }

    public async ValueTask DisposeAsync()
    {
        _scope?.Dispose();
        if (_factory != null)
            await _factory.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}
