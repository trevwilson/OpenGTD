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
    // Store connections by database name so factory can reuse them
    private static readonly Dictionary<string, SqliteConnection> _connections = new();

    /// <summary>
    /// Creates an in-memory database context for testing.
    /// Uses SQLite in-memory database which properly supports Complex Types.
    /// </summary>
    public static GTDDbContext CreateInMemoryContext(string? databaseName = null)
    {
        var dbName = databaseName ?? Guid.NewGuid().ToString();

        // Use a named in-memory database with shared cache so multiple connections work
        var connectionString = $"DataSource={dbName};Mode=Memory;Cache=Shared";
        var connection = new SqliteConnection(connectionString);
        connection.Open();

        // Store connection so it stays alive and can be reused by factory
        lock (_connections)
        {
            if (_connections.TryGetValue(dbName, out var existing))
            {
                existing.Close();
                existing.Dispose();
            }
            _connections[dbName] = connection;
        }

        var options = new DbContextOptionsBuilder<GTDDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new GTDDbContext(options);
        context.Database.EnsureCreated();

        return context;
    }

    /// <summary>
    /// Creates a mock IDbContextFactory for testing that shares the same SQLite connection.
    /// </summary>
    public static IDbContextFactory<GTDDbContext> CreateFactory(GTDDbContext context, string databaseName)
    {
        return new TestDbContextFactoryImpl(databaseName);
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
