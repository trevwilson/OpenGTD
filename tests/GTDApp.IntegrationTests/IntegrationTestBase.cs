using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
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
/// - Each test CLASS gets its own database, enabling parallel execution between classes
/// - Tests WITHIN a class run sequentially (via [NotInParallel(nameof(ClassName))] on each class)
/// - Each test truncates data before running for isolation within its class
///
/// IMPORTANT: Each test class MUST add [NotInParallel(nameof(ClassName))] attribute
/// to ensure tests within the class don't run concurrently and corrupt each other's data.
/// </summary>
public abstract class IntegrationTestBase : IAsyncDisposable
{
    private static PostgreSqlContainer? _sharedContainer;
    private static readonly SemaphoreSlim _containerLock = new(1, 1);
    private static readonly ConcurrentDictionary<string, string> _initializedDatabases = new();
    private static string? _currentMigrationsHash;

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

                // Clear any stale pooled connections from previous test runs
                NpgsqlConnection.ClearAllPools();
            }
            return _sharedContainer;
        }
        finally
        {
            _containerLock.Release();
        }
    }

    /// <summary>
    /// Computes a hash of all migration files to detect schema changes.
    /// When checking out different commits, this ensures the test database
    /// matches the current code's expected schema.
    /// </summary>
    private static string ComputeMigrationsHash()
    {
        if (_currentMigrationsHash != null)
            return _currentMigrationsHash;

        var migrationsPath = Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "GTDApp", "Infrastructure", "Migrations");

        migrationsPath = Path.GetFullPath(migrationsPath);

        if (!Directory.Exists(migrationsPath))
        {
            // Fallback: use assembly version as proxy for schema version
            _currentMigrationsHash = typeof(GTDDbContext).Assembly.GetName().Version?.ToString() ?? "unknown";
            return _currentMigrationsHash;
        }

        // Hash all migration .cs files (not Designer.cs - they're generated)
        var migrationFiles = Directory.GetFiles(migrationsPath, "*.cs")
            .Where(f => !f.EndsWith(".Designer.cs"))
            .OrderBy(f => f)
            .ToList();

        using var sha256 = SHA256.Create();
        var combinedContent = new StringBuilder();

        foreach (var file in migrationFiles)
        {
            combinedContent.Append(File.ReadAllText(file));
        }

        var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(combinedContent.ToString()));
        _currentMigrationsHash = Convert.ToHexString(hashBytes)[..16];
        return _currentMigrationsHash;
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
    /// Ensures the test database exists with the correct schema.
    /// Drops and recreates if migration hash doesn't match.
    /// </summary>
    private async Task EnsureDatabaseExistsAsync()
    {
        var currentHash = ComputeMigrationsHash();

        // Check if already initialized with correct schema
        if (_initializedDatabases.TryGetValue(_databaseName, out var storedHash) && storedHash == currentHash)
            return;

        var container = await GetContainerAsync();
        var adminConnectionString = container.GetConnectionString();

        await using var adminConnection = new NpgsqlConnection(adminConnectionString);
        await adminConnection.OpenAsync();

        await using var checkCmd = new NpgsqlCommand(
            $"SELECT EXISTS(SELECT 1 FROM pg_database WHERE datname = '{_databaseName}')",
            adminConnection);
        var dbExists = (bool)(await checkCmd.ExecuteScalarAsync() ?? false);

        if (dbExists && storedHash != currentHash)
        {
            // Schema changed - drop and recreate
            // Must terminate connections before dropping
            await using var terminateCmd = new NpgsqlCommand($@"
                SELECT pg_terminate_backend(pid)
                FROM pg_stat_activity
                WHERE datname = '{_databaseName}' AND pid <> pg_backend_pid()", adminConnection);
            await terminateCmd.ExecuteNonQueryAsync();

            await using var dropCmd = new NpgsqlCommand(
                $"DROP DATABASE \"{_databaseName}\"",
                adminConnection);
            await dropCmd.ExecuteNonQueryAsync();
            dbExists = false;
        }

        if (!dbExists)
        {
            await using var createCmd = new NpgsqlCommand(
                $"CREATE DATABASE \"{_databaseName}\"",
                adminConnection);
            await createCmd.ExecuteNonQueryAsync();
        }

        _initializedDatabases[_databaseName] = currentHash;
    }

    /// <summary>
    /// Truncates all application tables to ensure test isolation.
    /// Dynamically queries for tables to avoid hardcoded list getting stale.
    /// </summary>
    private async Task TruncateAllTablesAsync()
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        // Get all user tables, excluding EF migrations history
        await using var listCmd = new NpgsqlCommand(@"
            SELECT tablename FROM pg_tables
            WHERE schemaname = 'public'
            AND tablename != '__EFMigrationsHistory'", connection);

        var tables = new List<string>();
        await using (var reader = await listCmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                tables.Add($"\"{reader.GetString(0)}\"");
            }
        }

        if (tables.Count > 0)
        {
            await using var truncateCmd = new NpgsqlCommand(
                $"TRUNCATE TABLE {string.Join(", ", tables)} CASCADE", connection);
            await truncateCmd.ExecuteNonQueryAsync();
        }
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
    /// Creates a new DI scope for isolated service resolution.
    /// Use this when testing concurrent operations - each needs its own scope
    /// since DbContext is not thread-safe.
    /// </summary>
    protected IServiceScope CreateScope() => _factory.Services.CreateScope();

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
