using GTDApp.Domain.Entities;
using GTDApp.Infrastructure.Persistence;
using GTDApp.Infrastructure.Services;
using GTDApp.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace GTDApp.Tests.Unit.Services;

/// <summary>
/// Unit tests for ContextService.
/// </summary>
public class ContextServiceTests : IDisposable
{
    private readonly string _databaseName;
    private readonly GTDDbContext _context;
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly Mock<ILogger<ContextService>> _loggerMock;
    private readonly ContextService _service;

    public ContextServiceTests()
    {
        _databaseName = Guid.NewGuid().ToString();
        _context = TestDbContextFactory.CreateInMemoryContext(_databaseName);
        _contextFactory = TestDbContextFactory.CreateFactory(_context, _databaseName);
        _loggerMock = new Mock<ILogger<ContextService>>();
        _service = new ContextService(_contextFactory, _loggerMock.Object);
    }

    [Fact]
    public async Task GetActiveContextsAsync_ReturnsOnlyActiveContexts()
    {
        // Arrange
        var activeContext1 = TestDataBuilder.CreateContext(1, "@computer", isActive: true);
        var activeContext2 = TestDataBuilder.CreateContext(2, "@phone", isActive: true);
        var inactiveContext = TestDataBuilder.CreateContext(3, "@errands", isActive: false);

        _context.Contexts.AddRange(activeContext1, activeContext2, inactiveContext);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetActiveContextsAsync();

        // Assert
        result.Should().HaveCount(2);
        result.Should().OnlyContain(c => c.IsActive);
        result.Should().Contain(c => c.Name == "@computer");
        result.Should().Contain(c => c.Name == "@phone");
        result.Should().NotContain(c => c.Name == "@errands");
    }

    [Fact]
    public async Task GetActiveContextsAsync_ReturnsContextsOrderedBySortOrder()
    {
        // Arrange
        var context1 = TestDataBuilder.CreateContext(1, "@computer", isActive: true);
        context1.SortOrder = 3;
        
        var context2 = TestDataBuilder.CreateContext(2, "@phone", isActive: true);
        context2.SortOrder = 1;
        
        var context3 = TestDataBuilder.CreateContext(3, "@errands", isActive: true);
        context3.SortOrder = 2;

        _context.Contexts.AddRange(context1, context2, context3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetActiveContextsAsync();

        // Assert
        result.Should().HaveCount(3);
        result[0].Name.Should().Be("@phone");
        result[1].Name.Should().Be("@errands");
        result[2].Name.Should().Be("@computer");
    }

    [Fact]
    public async Task GetActiveContextsAsync_ReturnsEmptyListWhenNoActiveContexts()
    {
        // Arrange
        var inactiveContext1 = TestDataBuilder.CreateContext(1, "@computer", isActive: false);
        var inactiveContext2 = TestDataBuilder.CreateContext(2, "@phone", isActive: false);

        _context.Contexts.AddRange(inactiveContext1, inactiveContext2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetActiveContextsAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetActiveContextsAsync_ReturnsEmptyListWhenNoContextsExist()
    {
        // Act
        var result = await _service.GetActiveContextsAsync();

        // Assert
        result.Should().BeEmpty();
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}

