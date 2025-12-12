using GTDApp.Features.Inbox;
using GTDApp.Shared.Persistence;
using GTDApp.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace GTDApp.Tests.Features.Inbox;

/// <summary>
/// Unit tests for InboxService.
/// </summary>
public class InboxServiceTests : IDisposable
{
    private readonly string _databaseName;
    private readonly GTDDbContext _context;
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly Mock<ILogger<InboxService>> _loggerMock;
    private readonly InboxService _service;

    public InboxServiceTests()
    {
        _databaseName = Guid.NewGuid().ToString();
        _context = TestDbContextFactory.CreateInMemoryContext(_databaseName);
        _contextFactory = TestDbContextFactory.CreateFactory(_context, _databaseName);
        _loggerMock = new Mock<ILogger<InboxService>>();
        _service = new InboxService(_contextFactory, _loggerMock.Object);
    }

    [Fact]
    public async Task GetUnprocessedItemsAsync_ReturnsAllItems()
    {
        // Arrange - All items in inbox are unprocessed (processed items are deleted)
        var item1 = TestDataBuilder.CreateInboxItem("Item 1");
        var item2 = TestDataBuilder.CreateInboxItem("Item 2");
        var item3 = TestDataBuilder.CreateInboxItem("Item 3");

        _context.InboxItems.AddRange(item1, item2, item3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetUnprocessedItemsAsync();

        // Assert
        result.Should().HaveCount(3);
        result.Should().Contain(x => x.Title == "Item 1");
        result.Should().Contain(x => x.Title == "Item 2");
        result.Should().Contain(x => x.Title == "Item 3");
    }

    [Fact]
    public async Task GetUnprocessedItemsAsync_ReturnsItemsOrderedByCapturedAt()
    {
        // Arrange
        var item1 = TestDataBuilder.CreateInboxItem("First");
        item1.CapturedAt = DateTime.UtcNow.AddHours(-2);

        var item2 = TestDataBuilder.CreateInboxItem("Second");
        item2.CapturedAt = DateTime.UtcNow.AddHours(-1);

        var item3 = TestDataBuilder.CreateInboxItem("Third");
        item3.CapturedAt = DateTime.UtcNow;

        _context.InboxItems.AddRange(item1, item2, item3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetUnprocessedItemsAsync();

        // Assert
        result.Should().HaveCount(3);
        result[0].Title.Should().Be("First");
        result[1].Title.Should().Be("Second");
        result[2].Title.Should().Be("Third");
    }

    [Fact]
    public async Task GetNextUnprocessedItemAsync_ReturnsFirstItem()
    {
        // Arrange
        var item1 = TestDataBuilder.CreateInboxItem("First");
        item1.CapturedAt = DateTime.UtcNow.AddHours(-1);

        var item2 = TestDataBuilder.CreateInboxItem("Second");
        item2.CapturedAt = DateTime.UtcNow;

        _context.InboxItems.AddRange(item1, item2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetNextUnprocessedItemAsync();

        // Assert
        result.Should().NotBeNull();
        result!.Title.Should().Be("First");
    }

    [Fact]
    public async Task GetNextUnprocessedItemAsync_ReturnsNullWhenNoItems()
    {
        // Act
        var result = await _service.GetNextUnprocessedItemAsync();

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsItemWhenExists()
    {
        // Arrange
        var item = TestDataBuilder.CreateInboxItem("Test Item");
        _context.InboxItems.Add(item);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByIdAsync(item.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(item.Id);
        result.Title.Should().Be("Test Item");
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNullWhenNotExists()
    {
        // Act
        var result = await _service.GetByIdAsync(999);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_CreatesNewInboxItem()
    {
        // Act
        var result = await _service.CreateAsync("New Item", "Description");

        // Assert
        result.Should().NotBeNull();
        result.Title.Should().Be("New Item");
        result.Description.Should().Be("Description");
        result.Type.Should().Be(InboxItemType.Note.ToString());

        var savedItem = await _context.InboxItems.FindAsync(result.Id);
        savedItem.Should().NotBeNull();
        savedItem!.Title.Should().Be("New Item");
    }

    [Fact]
    public async Task CreateAsync_CreatesItemWithUtcTimestamp()
    {
        // Arrange
        var beforeCreation = DateTime.UtcNow;

        // Act
        var result = await _service.CreateAsync("New Item");

        // Assert
        var afterCreation = DateTime.UtcNow;
        result.CapturedAt.Should().BeOnOrAfter(beforeCreation);
        result.CapturedAt.Should().BeOnOrBefore(afterCreation);
    }

    [Fact]
    public async Task CreateAsync_LogsInformation()
    {
        // Act
        await _service.CreateAsync("New Item");

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Creating new inbox item")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_DeletesExistingItem()
    {
        // Arrange
        var item = TestDataBuilder.CreateInboxItem("To Delete");
        _context.InboxItems.Add(item);
        await _context.SaveChangesAsync();

        // Act
        await _service.DeleteAsync(item.Id);

        // Assert
        // Use a fresh context to verify database state (matches production behavior)
        using var assertContext = _contextFactory.CreateDbContext();
        var deletedItem = await assertContext.InboxItems.FindAsync(item.Id);
        deletedItem.Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_DoesNotThrowWhenItemNotFound()
    {
        // Act
        var act = async () => await _service.DeleteAsync(999);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task DeleteAsync_LogsWarningWhenItemNotFound()
    {
        // Act
        await _service.DeleteAsync(999);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("non-existent inbox item")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task GetUnprocessedCountAsync_ReturnsCorrectCount()
    {
        // Arrange - All items in inbox are unprocessed
        var item1 = TestDataBuilder.CreateInboxItem("Item 1");
        var item2 = TestDataBuilder.CreateInboxItem("Item 2");

        _context.InboxItems.AddRange(item1, item2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetUnprocessedCountAsync();

        // Assert
        result.Should().Be(2);
    }

    [Fact]
    public async Task GetUnprocessedCountAsync_ReturnsZeroWhenNoItems()
    {
        // Act
        var result = await _service.GetUnprocessedCountAsync();

        // Assert
        result.Should().Be(0);
    }

    [Fact]
    public async Task CreateAsync_FiresOnChangeEvent()
    {
        // Arrange
        var eventFired = false;
        _service.OnChange += () =>
        {
            eventFired = true;
            return Task.CompletedTask;
        };

        // Act
        await _service.CreateAsync("New Item");

        // Assert
        eventFired.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteAsync_FiresOnChangeEvent_WhenItemExists()
    {
        // Arrange
        var item = TestDataBuilder.CreateInboxItem("To Delete");
        _context.InboxItems.Add(item);
        await _context.SaveChangesAsync();

        var eventFired = false;
        _service.OnChange += () =>
        {
            eventFired = true;
            return Task.CompletedTask;
        };

        // Act
        await _service.DeleteAsync(item.Id);

        // Assert
        eventFired.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteAsync_DoesNotFireOnChangeEvent_WhenItemDoesNotExist()
    {
        // Arrange
        var eventFired = false;
        _service.OnChange += () =>
        {
            eventFired = true;
            return Task.CompletedTask;
        };

        // Act
        await _service.DeleteAsync(999);

        // Assert
        eventFired.Should().BeFalse();
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
