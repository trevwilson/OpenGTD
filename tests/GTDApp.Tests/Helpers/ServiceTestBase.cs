using System.Data.Common;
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
/// </summary>
public abstract class ServiceTestBase : IAsyncDisposable
{
    private static PostgreSqlContainer? _sharedContainer;
    private static readonly SemaphoreSlim _containerLock = new(1, 1);
    private static bool _databaseInitialized;
    private static string? _connectionString;

    private NpgsqlConnection _connection = null!;
    private DbTransaction _transaction = null!;

    /// <summary>
    /// DbContext for arranging test data. Uses the same transaction as the service.
    /// </summary>
    protected GTDDbContext Context { get; private set; } = null!;

    /// <summary>
    /// Factory that creates DbContexts sharing the same transaction.
    /// Inject this into services under test.
    /// </summary>
    protected IDbContextFactory<GTDDbContext> ContextFactory { get; private set; } = null!;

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

                // Add Include Error Detail for better diagnostics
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

        // Normalize path for cross-platform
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
        return Convert.ToHexString(hashBytes)[..16]; // First 16 chars is enough
    }

    /// <summary>
    /// Applies migrations once per test run and clears all data.
    /// Uses a hash of migration files to detect schema changes across commits.
    /// This ensures tests always run against the correct schema, even when
    /// checking out older commits to bisect test failures.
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

                // Check if schema hash matches (proactive detection of any schema drift)
                var needsRebuild = await SchemaNeedsRebuildAsync(context, currentHash);

                if (needsRebuild)
                {
                    // Drop all tables and recreate with current migrations
                    await DropAllTablesAsync(context);
                }

                try
                {
                    await context.Database.MigrateAsync();
                }
                catch (Npgsql.PostgresException ex) when (ex.SqlState == "42P07")
                {
                    // Fallback: table exists conflict - drop and recreate
                    await DropAllTablesAsync(context);
                    await context.Database.MigrateAsync();
                }

                // Store current hash for future runs
                await StoreSchemaHashAsync(context, currentHash);

                // Clear ALL data from previous test runs (container is reused)
                // TRUNCATE is fast and resets sequences; CASCADE handles FKs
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
            // Check if our schema hash table exists and has the current hash
            var storedHash = await context.Database
                .SqlQuery<string>($"SELECT hash AS \"Value\" FROM _schema_hash LIMIT 1")
                .FirstOrDefaultAsync();

            return storedHash != currentHash;
        }
        catch
        {
            // Table doesn't exist or query failed - needs rebuild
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

        // Start a transaction - everything in this test will be rolled back
        _transaction = await _connection.BeginTransactionAsync();

        // Create the context using this connection and transaction
        var options = new DbContextOptionsBuilder<GTDDbContext>()
            .UseNpgsql(_connection)
            .Options;

        Context = new GTDDbContext(options);
        await Context.Database.UseTransactionAsync(_transaction);

        // Create a factory that produces contexts sharing the same transaction
        ContextFactory = new TransactionalDbContextFactory(_connection, _transaction);
    }

    /// <summary>
    /// Creates a fresh DbContext for verification queries.
    /// Still uses the same transaction so changes are visible.
    /// </summary>
    protected GTDDbContext CreateAssertContext()
    {
        return ContextFactory.CreateDbContext();
    }

    [After(Test)]
    public async Task TearDownServiceTest()
    {
        // Rollback the transaction - all test data is discarded
        await _transaction.RollbackAsync();
        await _transaction.DisposeAsync();

        await Context.DisposeAsync();
        await _connection.DisposeAsync();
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

    /// <summary>
    /// DbContextFactory that creates contexts sharing a single transaction.
    /// This ensures all database operations within a test are isolated.
    /// </summary>
    private class TransactionalDbContextFactory : IDbContextFactory<GTDDbContext>
    {
        private readonly NpgsqlConnection _connection;
        private readonly DbTransaction _transaction;

        public TransactionalDbContextFactory(NpgsqlConnection connection, DbTransaction transaction)
        {
            _connection = connection;
            _transaction = transaction;
        }

        public GTDDbContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<GTDDbContext>()
                .UseNpgsql(_connection)
                .Options;

            var context = new GTDDbContext(options);
            context.Database.UseTransaction(_transaction);
            return context;
        }
    }
}
