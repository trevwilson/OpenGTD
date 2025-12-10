using GTDApp.Application.Common.Exceptions;
using GTDApp.Application.DTOs;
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

    [Fact]
    public async Task GetAllAsync_ReturnsAllContexts_OrderedBySortOrder()
    {
        // Arrange
        var context1 = TestDataBuilder.CreateContext(1, "computer", isActive: true);
        context1.SortOrder = 3;
        var context2 = TestDataBuilder.CreateContext(2, "phone", isActive: false);
        context2.SortOrder = 1;
        var context3 = TestDataBuilder.CreateContext(3, "errands", isActive: true);
        context3.SortOrder = 2;

        _context.Contexts.AddRange(context1, context2, context3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        result.Should().HaveCount(3);
        result[0].Name.Should().Be("phone");
        result[1].Name.Should().Be("errands");
        result[2].Name.Should().Be("computer");
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsContext_WhenExists()
    {
        // Arrange
        var context = TestDataBuilder.CreateContext(1, "computer");
        context.DisplayName = "@computer";
        context.Description = "Computer tasks";
        _context.Contexts.Add(context);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByIdAsync(1);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(1);
        result.Name.Should().Be("computer");
        result.DisplayName.Should().Be("@computer");
        result.Description.Should().Be("Computer tasks");
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenNotFound()
    {
        // Act
        var result = await _service.GetByIdAsync(999);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_CreatesContext_WithAutoGeneratedDisplayName()
    {
        // Arrange
        var dto = new CreateContextDto
        {
            Name = "computer",
            IsActive = true
        };

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be("computer");
        result.DisplayName.Should().Be("@computer");
        result.IsActive.Should().BeTrue();

        using var assertContext = _contextFactory.CreateDbContext();
        var saved = await assertContext.Contexts.FindAsync(result.Id);
        saved.Should().NotBeNull();
        saved!.DisplayName.Should().Be("@computer");
    }

    [Fact]
    public async Task CreateAsync_CreatesContext_WithProvidedDisplayName()
    {
        // Arrange
        var dto = new CreateContextDto
        {
            Name = "computer",
            DisplayName = "💻 Computer",
            IsActive = true
        };

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.DisplayName.Should().Be("💻 Computer");
    }

    [Fact]
    public async Task CreateAsync_CreatesContext_WithAutoCalculatedSortOrder()
    {
        // Arrange
        var existingContext = TestDataBuilder.CreateContext(1, "existing");
        existingContext.SortOrder = 5;
        _context.Contexts.Add(existingContext);
        await _context.SaveChangesAsync();

        var dto = new CreateContextDto
        {
            Name = "new",
            IsActive = true
        };

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.SortOrder.Should().Be(6);

        using var assertContext = _contextFactory.CreateDbContext();
        var saved = await assertContext.Contexts.FindAsync(result.Id);
        saved!.SortOrder.Should().Be(6);
    }

    [Fact]
    public async Task CreateAsync_CreatesContext_WithProvidedSortOrder()
    {
        // Arrange
        var dto = new CreateContextDto
        {
            Name = "new",
            IsActive = true,
            SortOrder = 10
        };

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.SortOrder.Should().Be(10);
    }

    [Fact]
    public async Task CreateAsync_ThrowsException_WhenNameNotUnique()
    {
        // Arrange
        var existing = TestDataBuilder.CreateContext(1, "computer");
        _context.Contexts.Add(existing);
        await _context.SaveChangesAsync();

        var dto = new CreateContextDto
        {
            Name = "computer",
            IsActive = true
        };

        // Act
        var act = async () => await _service.CreateAsync(dto);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already exists*");
    }

    [Fact]
    public async Task CreateAsync_ThrowsException_WhenNameNotUnique_CaseInsensitive()
    {
        // Arrange
        var existing = TestDataBuilder.CreateContext(1, "computer");
        _context.Contexts.Add(existing);
        await _context.SaveChangesAsync();

        var dto = new CreateContextDto
        {
            Name = "COMPUTER",
            IsActive = true
        };

        // Act
        var act = async () => await _service.CreateAsync(dto);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already exists*");
    }

    [Fact]
    public async Task UpdateAsync_UpdatesContext_WhenValid()
    {
        // Arrange
        var context = TestDataBuilder.CreateContext(1, "computer");
        context.DisplayName = "@computer";
        _context.Contexts.Add(context);
        await _context.SaveChangesAsync();

        var dto = new UpdateContextDto
        {
            Name = "laptop",
            DisplayName = "@laptop",
            Description = "Laptop tasks",
            Icon = "💻",
            IsActive = false,
            SortOrder = 5
        };

        // Act
        var result = await _service.UpdateAsync(1, dto);

        // Assert
        result.Name.Should().Be("laptop");
        result.DisplayName.Should().Be("@laptop");
        result.Description.Should().Be("Laptop tasks");
        result.Icon.Should().Be("💻");
        result.IsActive.Should().BeFalse();
        result.SortOrder.Should().Be(5);

        using var assertContext = _contextFactory.CreateDbContext();
        var updated = await assertContext.Contexts.FindAsync(1);
        updated!.Name.Should().Be("laptop");
        updated.DisplayName.Should().Be("@laptop");
    }

    [Fact]
    public async Task UpdateAsync_ThrowsException_WhenNotFound()
    {
        // Arrange
        var dto = new UpdateContextDto
        {
            Name = "test",
            IsActive = true
        };

        // Act
        var act = async () => await _service.UpdateAsync(999, dto);

        // Assert
        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task UpdateAsync_ThrowsException_WhenNameNotUnique()
    {
        // Arrange
        var context1 = TestDataBuilder.CreateContext(1, "computer");
        var context2 = TestDataBuilder.CreateContext(2, "phone");
        _context.Contexts.AddRange(context1, context2);
        await _context.SaveChangesAsync();

        var dto = new UpdateContextDto
        {
            Name = "phone",
            IsActive = true
        };

        // Act
        var act = async () => await _service.UpdateAsync(1, dto);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already exists*");
    }

    [Fact]
    public async Task UpdateAsync_AllowsSameName_ForSameContext()
    {
        // Arrange
        var context = TestDataBuilder.CreateContext(1, "computer");
        context.DisplayName = "@computer";
        _context.Contexts.Add(context);
        await _context.SaveChangesAsync();

        var dto = new UpdateContextDto
        {
            Name = "computer",
            DisplayName = "@computer",
            Description = "Updated description",
            IsActive = true
        };

        // Act
        var result = await _service.UpdateAsync(1, dto);

        // Assert
        result.Name.Should().Be("computer");
        result.Description.Should().Be("Updated description");
    }

    [Fact]
    public async Task DeleteAsync_DeletesContext_WhenValid()
    {
        // Arrange
        var context = TestDataBuilder.CreateContext(1, "computer");
        _context.Contexts.Add(context);
        await _context.SaveChangesAsync();

        // Act
        await _service.DeleteAsync(1);

        // Assert
        using var assertContext = _contextFactory.CreateDbContext();
        var deleted = await assertContext.Contexts.FindAsync(1);
        deleted.Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_ThrowsException_WhenNotFound()
    {
        // Act
        var act = async () => await _service.DeleteAsync(999);

        // Assert
        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task DeleteAsync_SetsActionItemContextToNull()
    {
        // Arrange
        var context = TestDataBuilder.CreateContext(1, "computer");
        _context.Contexts.Add(context);
        
        var actionItem = TestDataBuilder.CreateActionItem(1, "Test Action", contextId: 1);
        _context.ActionItems.Add(actionItem);
        await _context.SaveChangesAsync();

        // Act
        await _service.DeleteAsync(1);

        // Assert
        using var assertContext = _contextFactory.CreateDbContext();
        var action = await assertContext.ActionItems.FindAsync(1);
        action.Should().NotBeNull();
        action!.ContextId.Should().BeNull();
    }

    [Fact]
    public async Task ReorderAsync_UpdatesSortOrder_Correctly()
    {
        // Arrange
        var context1 = TestDataBuilder.CreateContext(1, "first");
        context1.SortOrder = 1;
        var context2 = TestDataBuilder.CreateContext(2, "second");
        context2.SortOrder = 2;
        var context3 = TestDataBuilder.CreateContext(3, "third");
        context3.SortOrder = 3;

        _context.Contexts.AddRange(context1, context2, context3);
        await _context.SaveChangesAsync();

        // Act - Reorder to: 3, 1, 2
        await _service.ReorderAsync(new List<int> { 3, 1, 2 });

        // Assert
        using var assertContext = _contextFactory.CreateDbContext();
        var updated1 = await assertContext.Contexts.FindAsync(1);
        var updated2 = await assertContext.Contexts.FindAsync(2);
        var updated3 = await assertContext.Contexts.FindAsync(3);

        updated1!.SortOrder.Should().Be(2); // Second position
        updated2!.SortOrder.Should().Be(3); // Third position
        updated3!.SortOrder.Should().Be(1); // First position
    }

    [Fact]
    public async Task ReorderAsync_ThrowsException_WhenIdNotFound()
    {
        // Arrange
        var context1 = TestDataBuilder.CreateContext(1, "first");
        _context.Contexts.Add(context1);
        await _context.SaveChangesAsync();

        // Act
        var act = async () => await _service.ReorderAsync(new List<int> { 1, 999 });

        // Assert
        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task ReorderAsync_ThrowsException_WhenListIsEmpty()
    {
        // Act
        var act = async () => await _service.ReorderAsync(new List<int>());

        // Assert
        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task ReorderAsync_ThrowsException_WhenListIsNull()
    {
        // Act
        var act = async () => await _service.ReorderAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentException>();
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}

