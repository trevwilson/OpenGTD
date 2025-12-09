using GTDApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GTDApp.Tests.Helpers;

/// <summary>
/// Factory for creating test database contexts.
/// </summary>
public static class TestDbContextFactory
{
    /// <summary>
    /// Creates an in-memory database context for testing.
    /// </summary>
    public static GTDDbContext CreateInMemoryContext(string? databaseName = null)
    {
        var options = new DbContextOptionsBuilder<GTDDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString())
            .Options;

        return new GTDDbContext(options);
    }

    /// <summary>
    /// Creates a mock IDbContextFactory for testing that uses the same database as the provided context.
    /// </summary>
    public static IDbContextFactory<GTDDbContext> CreateFactory(GTDDbContext context, string databaseName)
    {
        // For in-memory databases, we need to use the same database name
        var options = new DbContextOptionsBuilder<GTDDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new TestDbContextFactoryImpl(options, databaseName);
    }

    private class TestDbContextFactoryImpl : IDbContextFactory<GTDDbContext>
    {
        private readonly DbContextOptions<GTDDbContext> _options;

        public TestDbContextFactoryImpl(DbContextOptions<GTDDbContext> options, string databaseName)
        {
            _options = options;
        }

        public GTDDbContext CreateDbContext()
        {
            return new GTDDbContext(_options);
        }
    }
}

