using GTDApp.Shared.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace GTDApp.Tests.Helpers;

/// <summary>
/// Factory for creating test database contexts.
/// Uses SQLite in-memory database which properly supports Complex Types
/// (unlike the EF InMemory provider).
/// </summary>
public static class TestDbContextFactory
{
    // Keep connections alive per database name to prevent in-memory DB from being destroyed
    private static readonly Dictionary<string, SqliteConnection> _keepAliveConnections = new();
    private static readonly object _lock = new();

    /// <summary>
    /// Creates an in-memory database context for testing.
    /// Uses SQLite in-memory database which properly supports Complex Types.
    /// </summary>
    public static GTDDbContext CreateInMemoryContext(string? databaseName = null)
    {
        var dbName = databaseName ?? Guid.NewGuid().ToString();

        // Use a named in-memory database with shared cache so multiple connections work
        var connectionString = $"DataSource={dbName};Mode=Memory;Cache=Shared";

        // Keep a connection alive to prevent the in-memory database from being destroyed
        lock (_lock)
        {
            if (!_keepAliveConnections.ContainsKey(dbName))
            {
                var keepAlive = new SqliteConnection(connectionString);
                keepAlive.Open();
                _keepAliveConnections[dbName] = keepAlive;
            }
        }

        var connection = new SqliteConnection(connectionString);
        connection.Open();

        var options = new DbContextOptionsBuilder<GTDDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new GTDDbContext(options);
        context.Database.EnsureCreated();

        // Clear seed data so tests start with an empty database
        ClearSeedData(context);

        return context;
    }

    /// <summary>
    /// Clears any seed data that was added by HasData() in entity configurations.
    /// Tests should start with an empty database.
    /// </summary>
    private static void ClearSeedData(GTDDbContext context)
    {
        // Remove seeded Contexts
        context.Contexts.RemoveRange(context.Contexts);
        context.SaveChanges();
    }

    /// <summary>
    /// Creates a mock IDbContextFactory for testing that shares the same SQLite connection.
    /// </summary>
    public static IDbContextFactory<GTDDbContext> CreateFactory(GTDDbContext context, string databaseName)
    {
        return new TestDbContextFactoryImpl(databaseName);
    }

    /// <summary>
    /// Cleans up the database for the given name. Call this in test Dispose().
    /// </summary>
    public static void CleanupDatabase(string databaseName)
    {
        lock (_lock)
        {
            if (_keepAliveConnections.TryGetValue(databaseName, out var connection))
            {
                connection.Close();
                connection.Dispose();
                _keepAliveConnections.Remove(databaseName);
            }
        }
    }

    private class TestDbContextFactoryImpl : IDbContextFactory<GTDDbContext>
    {
        private readonly string _databaseName;

        public TestDbContextFactoryImpl(string databaseName)
        {
            _databaseName = databaseName;
        }

        public GTDDbContext CreateDbContext()
        {
            var connectionString = $"DataSource={_databaseName};Mode=Memory;Cache=Shared";
            var options = new DbContextOptionsBuilder<GTDDbContext>()
                .UseSqlite(connectionString)
                .Options;

            return new GTDDbContext(options);
        }
    }
}
