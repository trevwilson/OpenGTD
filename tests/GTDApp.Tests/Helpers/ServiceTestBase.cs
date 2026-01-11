using System.Security.Cryptography;
using System.Text;
using GTDApp.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace GTDApp.Tests.Helpers;

/// <summary>
/// Base class for service unit tests using Testcontainers PostgreSQL.
/// Provides transaction-based isolation - each test runs in a transaction that
/// gets rolled back, ensuring tests don't interfere with each other.
///
/// Benefits over SQLite in-memory:
/// - Tests run against the same database engine as production (PostgreSQL)
/// - Catches SQL dialect differences and PostgreSQL-specific behavior
/// - Still fast due to shared container and transaction rollback
///
/// Pattern: Each test gets a single scoped DbContext, matching production behavior
/// where each HTTP request gets one DbContext. Services receive the same DbContext
/// instance via constructor injection.
/// </summary>
public abstract class ServiceTestBase : IAsyncDisposable
{
    private static PostgreSqlContainer? _sharedContainer;
    private static readonly SemaphoreSlim _containerLock = new(1, 1);
    private static bool _databaseInitialized;
    private static string? _connectionString;

    private NpgsqlConnection _connection = null!;
    private Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction _transaction = null!;

    /// <summary>
    /// The scoped DbContext for this test. Inject this into services under test.
    /// All services in a test share this same instance, matching production behavior.
    /// </summary>
    protected GTDDbContext Context { get; private set; } = null!;

    /// <summary>
    /// Gets the shared PostgreSQL container and connection string.
    /// Container is reused across all tests for performance.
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
                _sharedContainer = new PostgreSqlBuilder("postgres:16-alpine")
                    .WithReuse(true)
                    .Build();
                await _sharedContainer.StartAsync();

                var builder = new NpgsqlConnectionStringBuilder(_sharedContainer.GetConnectionString())
                {
                    IncludeErrorDetail = true
                };
                _connectionString = builder.ConnectionString;

                // Clear any stale pooled connections from previous test runs
                NpgsqlConnection.ClearAllPools();
            }
            return _connectionString!;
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
        var migrationsPath = Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "GTDApp", "Infrastructure", "Migrations");

        migrationsPath = Path.GetFullPath(migrationsPath);

        if (!Directory.Exists(migrationsPath))
        {
            // Fallback: use assembly version as proxy for schema version
            return typeof(GTDDbContext).Assembly.GetName().Version?.ToString() ?? "unknown";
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
        return Convert.ToHexString(hashBytes)[..16];
    }

    /// <summary>
    /// Applies migrations once per test run and clears all data.
    /// Uses a hash of migration files to detect schema changes across commits.
    /// </summary>
    private static async Task EnsureDatabaseInitializedAsync(string connectionString)
    {
        if (_databaseInitialized)
            return;

        await _containerLock.WaitAsync();
        try
        {
            if (!_databaseInitialized)
            {
                var options = new DbContextOptionsBuilder<GTDDbContext>()
                    .UseNpgsql(connectionString)
                    .Options;

                await using var context = new GTDDbContext(options);
                var currentHash = ComputeMigrationsHash();

                var needsRebuild = await SchemaNeedsRebuildAsync(context, currentHash);

                if (needsRebuild)
                {
                    await DropAllTablesAsync(context);
                }

                try
                {
                    await context.Database.MigrateAsync();
                }
                catch (Npgsql.PostgresException ex) when (ex.SqlState == "42P07")
                {
                    // Table already exists - drop and retry
                    await DropAllTablesAsync(context);
                    await context.Database.MigrateAsync();
                }

                await StoreSchemaHashAsync(context, currentHash);

                await context.Database.ExecuteSqlRawAsync(@"
                    TRUNCATE TABLE ""Attachments"", ""ActionItems"", ""Projects"",
                                 ""SomedayMaybeItems"", ""ReferenceItems"", ""InboxItems"",
                                 ""Contexts"", ""ReviewLogs"", ""Tags"", ""ReferenceTags"",
                                 ""TaskDependencies"" CASCADE");

                _databaseInitialized = true;
            }
        }
        finally
        {
            _containerLock.Release();
        }
    }

    private static async Task<bool> SchemaNeedsRebuildAsync(GTDDbContext context, string currentHash)
    {
        try
        {
            var storedHash = await context.Database
                .SqlQuery<string>($"SELECT hash AS \"Value\" FROM _schema_hash LIMIT 1")
                .FirstOrDefaultAsync();

            return storedHash != currentHash;
        }
        catch
        {
            // Table doesn't exist yet - need to build schema
            return true;
        }
    }

    private static async Task StoreSchemaHashAsync(GTDDbContext context, string hash)
    {
        await context.Database.ExecuteSqlRawAsync(
            "CREATE TABLE IF NOT EXISTS _schema_hash (hash TEXT PRIMARY KEY)");
        await context.Database.ExecuteSqlRawAsync("DELETE FROM _schema_hash");
        await context.Database.ExecuteSqlAsync($"INSERT INTO _schema_hash (hash) VALUES ({hash})");
    }

    private static async Task DropAllTablesAsync(GTDDbContext context)
    {
        await context.Database.ExecuteSqlRawAsync(@"
            DO $$ DECLARE
                r RECORD;
            BEGIN
                FOR r IN (SELECT tablename FROM pg_tables WHERE schemaname = 'public') LOOP
                    EXECUTE 'DROP TABLE IF EXISTS ""' || r.tablename || '"" CASCADE';
                END LOOP;
            END $$;");
    }

    [Before(Test)]
    public async Task SetUpServiceTest()
    {
        var connectionString = await GetConnectionStringAsync();
        await EnsureDatabaseInitializedAsync(connectionString);

        // Open a dedicated connection for this test
        _connection = new NpgsqlConnection(connectionString);
        await _connection.OpenAsync();

        // Create the DbContext using this connection
        var options = new DbContextOptionsBuilder<GTDDbContext>()
            .UseNpgsql(_connection)
            .Options;

        Context = new GTDDbContext(options);

        // Important: Let EF Core create and manage the transaction via BeginTransactionAsync().
        // Do NOT use connection.BeginTransactionAsync() + context.Database.UseTransaction() -
        // that pattern causes state synchronization issues between Npgsql and EF Core
        // under parallel test execution, resulting in "connection already executing" errors.
        _transaction = await Context.Database.BeginTransactionAsync();
    }

    [After(Test)]
    public async Task TearDownServiceTest()
    {
        // When EF Core owns the transaction (via BeginTransactionAsync), we must
        // rollback before disposing the context, as the transaction is tied to it.
        // Errors during cleanup are logged but don't fail the test - the test
        // already passed or failed, and we want to clean up as much as possible.
        Exception? cleanupError = null;

        try
        {
            await _transaction.RollbackAsync();
        }
        catch (Exception ex)
        {
            cleanupError = ex;
        }

        try
        {
            await _transaction.DisposeAsync();
        }
        catch
        {
            // Transaction may already be disposed by rollback
        }

        try
        {
            await Context.DisposeAsync();
        }
        catch (Exception ex)
        {
            cleanupError ??= ex;
        }

        try
        {
            await _connection.DisposeAsync();
        }
        catch (Exception ex)
        {
            cleanupError ??= ex;
        }

        // Log cleanup errors to console for debugging, but don't throw
        if (cleanupError != null)
        {
            Console.WriteLine($"[ServiceTestBase] Cleanup warning: {cleanupError.GetType().Name}: {cleanupError.Message}");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_transaction != null)
        {
            await _transaction.DisposeAsync();
        }
        if (Context != null)
        {
            await Context.DisposeAsync();
        }
        if (_connection != null)
        {
            await _connection.DisposeAsync();
        }
        GC.SuppressFinalize(this);
    }
}
