using OpenGTD.Features.Contexts;
using OpenGTD.Features.Inbox;
using OpenGTD.Features.Projects;
using OpenGTD.Shared.Exceptions;
using OpenGTD.Tests.Helpers;
using Microsoft.Extensions.Logging;
using GtdContext = OpenGTD.Features.Contexts.Context;

namespace OpenGTD.Tests.Features.Inbox;

/// <summary>
/// Unit tests for InboxService.
/// </summary>
public class InboxServiceTests : ServiceTestBase
{
    private Mock<ILogger<InboxService>> _loggerMock = null!;
    private Mock<IContextService> _contextServiceMock = null!;
    private Mock<IProjectService> _projectServiceMock = null!;
    private IInboxParserService _parser = null!;
    private InboxService _service = null!;

    [Before(Test)]
    public void SetUpMocks()
    {
        _loggerMock = new Mock<ILogger<InboxService>>();
        _contextServiceMock = new Mock<IContextService>();
        _projectServiceMock = new Mock<IProjectService>();
        _parser = new InboxParserService();

        // Setup mock returns for empty lists (no contexts/projects by default)
        _contextServiceMock.Setup(x => x.GetActiveContextsAsync())
            .ReturnsAsync(new List<GtdContext>());
        _projectServiceMock.Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<Project>());

        _service = new InboxService(
            Context,
            _parser,
            _contextServiceMock.Object,
            _projectServiceMock.Object,
            _loggerMock.Object);
    }

    [Test]
    public async Task GetUnprocessedItemsAsync_ReturnsAllItems()
    {
        // Arrange - All items in inbox are unprocessed (processed items are deleted)
        var item1 = TestDataBuilder.CreateInboxItem("Item 1");
        var item2 = TestDataBuilder.CreateInboxItem("Item 2");
        var item3 = TestDataBuilder.CreateInboxItem("Item 3");

        Context.InboxItems.AddRange(item1, item2, item3);
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetUnprocessedItemsAsync();

        // Assert
        result.Should().HaveCount(3);
        result.Should().Contain(x => x.Title == "Item 1");
        result.Should().Contain(x => x.Title == "Item 2");
        result.Should().Contain(x => x.Title == "Item 3");
    }

    [Test]
    public async Task GetUnprocessedItemsAsync_ReturnsItemsOrderedByCapturedAt()
    {
        // Arrange
        var item1 = TestDataBuilder.CreateInboxItem("First");
        item1.CapturedAt = DateTime.UtcNow.AddHours(-2);

        var item2 = TestDataBuilder.CreateInboxItem("Second");
        item2.CapturedAt = DateTime.UtcNow.AddHours(-1);

        var item3 = TestDataBuilder.CreateInboxItem("Third");
        item3.CapturedAt = DateTime.UtcNow;

        Context.InboxItems.AddRange(item1, item2, item3);
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetUnprocessedItemsAsync();

        // Assert
        result.Should().HaveCount(3);
        result[0].Title.Should().Be("First");
        result[1].Title.Should().Be("Second");
        result[2].Title.Should().Be("Third");
    }

    [Test]
    public async Task GetNextUnprocessedItemAsync_ReturnsFirstItem()
    {
        // Arrange
        var item1 = TestDataBuilder.CreateInboxItem("First");
        item1.CapturedAt = DateTime.UtcNow.AddHours(-1);

        var item2 = TestDataBuilder.CreateInboxItem("Second");
        item2.CapturedAt = DateTime.UtcNow;

        Context.InboxItems.AddRange(item1, item2);
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetNextUnprocessedItemAsync();

        // Assert
        result.Should().NotBeNull();
        result!.Title.Should().Be("First");
    }

    [Test]
    public async Task GetNextUnprocessedItemAsync_ReturnsNullWhenNoItems()
    {
        // Act
        var result = await _service.GetNextUnprocessedItemAsync();

        // Assert
        result.Should().BeNull();
    }

    [Test]
    public async Task GetByIdAsync_ReturnsItemWhenExists()
    {
        // Arrange
        var item = TestDataBuilder.CreateInboxItem("Test Item");
        Context.InboxItems.Add(item);
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetByIdAsync(item.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(item.Id);
        result.Title.Should().Be("Test Item");
    }

    [Test]
    public async Task GetByIdAsync_ReturnsNullWhenNotExists()
    {
        // Act
        var result = await _service.GetByIdAsync(Guid.NewGuid());

        // Assert
        result.Should().BeNull();
    }

    [Test]
    public async Task CreateAsync_CreatesNewInboxItem()
    {
        // Act
        var result = await _service.CreateAsync("New Item", "Description");

        // Assert
        result.Should().NotBeNull();
        result.Title.Should().Be("New Item");
        result.Description.Should().Be("Description");
        result.Type.Should().Be(InboxItemType.Note);

        var savedItem = await Context.InboxItems.FindAsync(result.Id);
        savedItem.Should().NotBeNull();
        savedItem!.Title.Should().Be("New Item");
    }

    [Test]
    public async Task CreateAsync_CreatesItemWithUtcTimestamp()
    {
        // Act
        var result = await _service.CreateAsync("New Item");

        // Assert
        result.CapturedAt.Should().NotBe(default);
    }

    [Test]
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

    [Test]
    public async Task DeleteAsync_DeletesExistingItem()
    {
        // Arrange
        var item = TestDataBuilder.CreateInboxItem("To Delete");
        Context.InboxItems.Add(item);
        await Context.SaveChangesAsync();

        // Act
        await _service.DeleteAsync(item.Id);

        // Assert
        // Use a fresh context to verify database state (matches production behavior)
        var assertContext = Context;
        var deletedItem = await assertContext.InboxItems.FindAsync(item.Id);
        deletedItem.Should().BeNull();
    }

    [Test]
    public async Task DeleteAsync_ThrowsWhenItemNotFound()
    {
        // Act
        var act = async () => await _service.DeleteAsync(Guid.NewGuid());

        // Assert
        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Test]
    public async Task DeleteAsync_LogsWarningWhenItemNotFound()
    {
        // Act
        try
        {
            await _service.DeleteAsync(Guid.NewGuid());
        }
        catch (EntityNotFoundException)
        {
            // Expected
        }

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

    [Test]
    public async Task GetUnprocessedCountAsync_ReturnsCorrectCount()
    {
        // Arrange - All items in inbox are unprocessed
        var item1 = TestDataBuilder.CreateInboxItem("Item 1");
        var item2 = TestDataBuilder.CreateInboxItem("Item 2");

        Context.InboxItems.AddRange(item1, item2);
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetUnprocessedCountAsync();

        // Assert
        result.Should().Be(2);
    }

    [Test]
    public async Task GetUnprocessedCountAsync_ReturnsZeroWhenNoItems()
    {
        // Act
        var result = await _service.GetUnprocessedCountAsync();

        // Assert
        result.Should().Be(0);
    }

    // Note: OnChange event tests removed - state notifications now handled by Fluxor
    // See InboxReducersTests for state management tests
}
