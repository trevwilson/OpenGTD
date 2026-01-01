using GTDApp.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GTDApp.Tests.Integration;

/// <summary>
/// Base class for integration tests that use real services wired via DI.
/// Uses WebApplicationFactory to bootstrap the real application, ensuring
/// DI registrations match production exactly. Only the database and file
/// storage are swapped for test-friendly implementations.
/// </summary>
public abstract class IntegrationTestBase : IDisposable
{
    private readonly GTDAppWebApplicationFactory _factory;
    private readonly IServiceScope _scope;

    /// <summary>
    /// Scoped service provider for resolving services.
    /// Scoped services (like IInboxService) must be resolved from a scope,
    /// not from the root provider.
    /// </summary>
    protected IServiceProvider Services { get; }

    protected IntegrationTestBase()
    {
        _factory = new GTDAppWebApplicationFactory();
        _factory.EnsureDatabaseCreated();

        // Create a scope for resolving scoped services
        // This matches how services are resolved in production (per-request scope)
        _scope = _factory.Services.CreateScope();
        Services = _scope.ServiceProvider;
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

    public void Dispose()
    {
        _scope.Dispose();
        _factory.Dispose();
        GC.SuppressFinalize(this);
    }
}
