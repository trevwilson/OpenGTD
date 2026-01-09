using System.Data.Common;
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
    /// Applies migrations once per test run and clears all data.
    /// This ensures tests start with a clean database regardless of what
    /// previous test runs (which may have committed data) left behind.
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
                await context.Database.MigrateAsync();

                // Clear ALL data from previous test runs (container is reused)
                // TRUNCATE is fast and resets sequences; CASCADE handles FKs
                // Include Tags and ReferenceTags to avoid unique constraint conflicts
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
