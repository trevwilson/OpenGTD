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
}

