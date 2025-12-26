using GTDApp.Features.Actions;
using GTDApp.Features.Contexts;
using GTDApp.Features.SomedayMaybe;
using GTDApp.Shared;
using GTDApp.Shared.Exceptions;
using GTDApp.Shared.Persistence;
using GTDApp.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace GTDApp.Tests.Features.SomedayMaybe;

/// <summary>
/// Unit tests for SomedayMaybeService.
/// </summary>
public class SomedayMaybeServiceTests : IDisposable
{
    private readonly string _databaseName;
    private readonly GTDDbContext _context;
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly Mock<ILogger<SomedayMaybeService>> _loggerMock;
    private readonly Mock<IActionService> _actionServiceMock;
    private readonly SomedayMaybeService _service;

    public SomedayMaybeServiceTests()
    {
        _databaseName = Guid.NewGuid().ToString();
        _context = TestDbContextFactory.CreateInMemoryContext(_databaseName);
        _contextFactory = TestDbContextFactory.CreateFactory(_context, _databaseName);
        _loggerMock = new Mock<ILogger<SomedayMaybeService>>();
        _actionServiceMock = new Mock<IActionService>();
        _service = new SomedayMaybeService(_contextFactory, _loggerMock.Object, _actionServiceMock.Object);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAllItems()
    {
        // Arrange
        var item1 = new SomedayMaybeItem { Title = "Item 1", Category = "Travel", CreatedAt = DateTime.UtcNow };
        var item2 = new SomedayMaybeItem { Title = "Item 2", Category = "Learning", CreatedAt = DateTime.UtcNow };
        var item3 = new SomedayMaybeItem { Title = "Item 3", CreatedAt = DateTime.UtcNow }; // No category

        _context.SomedayMaybeItems.AddRange(item1, item2, item3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        result.Should().HaveCount(3);
        result.Should().Contain(i => i.Title == "Item 1");
        result.Should().Contain(i => i.Title == "Item 2");
        result.Should().Contain(i => i.Title == "Item 3");
    }

    [Fact]
    public async Task GetAllAsync_FiltersByCategory()
    {
        // Arrange
        var item1 = new SomedayMaybeItem { Title = "Item 1", Category = "Travel", CreatedAt = DateTime.UtcNow };
        var item2 = new SomedayMaybeItem { Title = "Item 2", Category = "Learning", CreatedAt = DateTime.UtcNow };
        var item3 = new SomedayMaybeItem { Title = "Item 3", Category = "Travel", CreatedAt = DateTime.UtcNow };

        _context.SomedayMaybeItems.AddRange(item1, item2, item3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync("Travel");

        // Assert
        result.Should().HaveCount(2);
        result.Should().OnlyContain(i => i.Category == "Travel");
        result.Should().Contain(i => i.Title == "Item 1");
        result.Should().Contain(i => i.Title == "Item 3");
    }

    [Fact]
    public async Task GetAllAsync_OrdersByCategoryThenReviewDate()
    {
        // Arrange
        var item1 = new SomedayMaybeItem { Title = "A", Category = "Travel", ReviewDate = DateTime.UtcNow.AddDays(10), CreatedAt = DateTime.UtcNow };
        var item2 = new SomedayMaybeItem { Title = "B", Category = "Learning", ReviewDate = DateTime.UtcNow.AddDays(5), CreatedAt = DateTime.UtcNow };
        var item3 = new SomedayMaybeItem { Title = "C", Category = "Travel", ReviewDate = DateTime.UtcNow.AddDays(1), CreatedAt = DateTime.UtcNow };
        var item4 = new SomedayMaybeItem { Title = "D", CreatedAt = DateTime.UtcNow }; // No category

        _context.SomedayMaybeItems.AddRange(item4, item2, item3, item1);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        result.Should().HaveCount(4);
        // Items with categories should come first, ordered by category
        result[0].Category.Should().Be("Learning");
        result[1].Category.Should().Be("Travel");
        result[2].Category.Should().Be("Travel");
        // Items without category go to the end
        result[3].Category.Should().BeNull();
        // Within same category, ordered by review date
        result[1].ReviewDate.HasValue.Should().BeTrue();
        result[2].ReviewDate.HasValue.Should().BeTrue();
        result[1].ReviewDate!.Value.Should().BeBefore(result[2].ReviewDate!.Value);
    }

    [Fact]
    public async Task GetCategoriesAsync_ReturnsAllUniqueCategories()
    {
        // Arrange
        var item1 = new SomedayMaybeItem { Title = "Item 1", Category = "Travel", CreatedAt = DateTime.UtcNow };
        var item2 = new SomedayMaybeItem { Title = "Item 2", Category = "Learning", CreatedAt = DateTime.UtcNow };
        var item3 = new SomedayMaybeItem { Title = "Item 3", Category = "Travel", CreatedAt = DateTime.UtcNow };
        var item4 = new SomedayMaybeItem { Title = "Item 4", CreatedAt = DateTime.UtcNow }; // No category

        _context.SomedayMaybeItems.AddRange(item1, item2, item3, item4);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetCategoriesAsync();

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain("Learning");
        result.Should().Contain("Travel");
        result.Should().BeInAscendingOrder();
    }

    [Fact]
    public async Task GetCategoriesAsync_ReturnsEmptyListWhenNoCategories()
    {
        // Arrange
        var item1 = new SomedayMaybeItem { Title = "Item 1", CreatedAt = DateTime.UtcNow };
        var item2 = new SomedayMaybeItem { Title = "Item 2", CreatedAt = DateTime.UtcNow };

        _context.SomedayMaybeItems.AddRange(item1, item2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetCategoriesAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetItemsDueForReviewAsync_ReturnsOnlyItemsDueForReview()
    {
        // Arrange
        var today = DateTime.UtcNow.Date;
        var item1 = new SomedayMaybeItem { Title = "Overdue", ReviewDate = today.AddDays(-5), CreatedAt = DateTime.UtcNow };
        var item2 = new SomedayMaybeItem { Title = "Due Today", ReviewDate = today, CreatedAt = DateTime.UtcNow };
        var item3 = new SomedayMaybeItem { Title = "Due Soon", ReviewDate = today.AddDays(3), CreatedAt = DateTime.UtcNow }; // Future - should NOT be included
        var item4 = new SomedayMaybeItem { Title = "Future", ReviewDate = today.AddDays(10), CreatedAt = DateTime.UtcNow }; // Future - should NOT be included
        var item5 = new SomedayMaybeItem { Title = "No Review Date", CreatedAt = DateTime.UtcNow }; // No review date - should NOT be included

        _context.SomedayMaybeItems.AddRange(item1, item2, item3, item4, item5);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetItemsDueForReviewAsync();

        // Assert
        result.Should().HaveCount(2); // Only overdue and due today
        result.Should().Contain(i => i.Title == "Overdue");
        result.Should().Contain(i => i.Title == "Due Today");
        result.Should().NotContain(i => i.Title == "Due Soon"); // Future date
        result.Should().NotContain(i => i.Title == "Future"); // Future date
        result.Should().NotContain(i => i.Title == "No Review Date"); // No review date
    }

    [Fact]
    public async Task GetItemsDueForReviewAsync_OrdersByReviewDate()
    {
        // Arrange
        var today = DateTime.UtcNow.Date;
        var item1 = new SomedayMaybeItem { Title = "Due Today", ReviewDate = today, CreatedAt = DateTime.UtcNow };
        var item2 = new SomedayMaybeItem { Title = "Overdue", ReviewDate = today.AddDays(-5), CreatedAt = DateTime.UtcNow };
        var item3 = new SomedayMaybeItem { Title = "Also Overdue", ReviewDate = today.AddDays(-2), CreatedAt = DateTime.UtcNow };

        _context.SomedayMaybeItems.AddRange(item1, item2, item3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetItemsDueForReviewAsync();

        // Assert
        result.Should().HaveCount(3);
        // Should be ordered by ReviewDate ascending (oldest first)
        result[0].ReviewDate.HasValue.Should().BeTrue();
        result[0].ReviewDate!.Value.Date.Should().Be(today.AddDays(-5));
        result[1].ReviewDate.HasValue.Should().BeTrue();
        result[1].ReviewDate!.Value.Date.Should().Be(today.AddDays(-2));
        result[2].ReviewDate.HasValue.Should().BeTrue();
        result[2].ReviewDate!.Value.Date.Should().Be(today);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsItemWhenExists()
    {
        // Arrange
        var item = new SomedayMaybeItem
        {
            Title = "Test Item",
            Description = "Test Description",
            Category = "Test Category",
            ReviewDate = DateTime.UtcNow.AddDays(7),
            CreatedAt = DateTime.UtcNow
        };
        _context.SomedayMaybeItems.Add(item);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByIdAsync(item.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(item.Id);
        result.Title.Should().Be("Test Item");
        result.Description.Should().Be("Test Description");
        result.Category.Should().Be("Test Category");
        result.ReviewDate.Should().NotBeNull();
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
    public async Task UpdateAsync_UpdatesItem_WhenValid()
    {
        // Arrange
        var item = new SomedayMaybeItem
        {
            Title = "Original Title",
            Description = "Original Description",
            Category = "Original Category",
            ReviewDate = DateTime.UtcNow.AddDays(30),
            CreatedAt = DateTime.UtcNow
        };
        _context.SomedayMaybeItems.Add(item);
        await _context.SaveChangesAsync();

        var dto = new UpdateSomedayMaybeDto
        {
            Title = "Updated Title",
            Description = "Updated Description",
            Category = "Updated Category",
            ReviewDate = DateTime.UtcNow.AddDays(60)
        };

        // Act
        var result = await _service.UpdateAsync(item.Id, dto);

        // Assert
        result.Should().NotBeNull();
        result.Title.Should().Be("Updated Title");
        result.Description.Should().Be("Updated Description");
        result.Category.Should().Be("Updated Category");
        result.ReviewDate.Should().NotBeNull();

        using var assertContext = _contextFactory.CreateDbContext();
        var updated = await assertContext.SomedayMaybeItems.FindAsync(item.Id);
        updated.Should().NotBeNull();
        updated!.Title.Should().Be("Updated Title");
        updated.Description.Should().Be("Updated Description");
        updated.Category.Should().Be("Updated Category");
    }

    [Fact]
    public async Task UpdateAsync_ThrowsException_WhenNotFound()
    {
        // Arrange
        var dto = new UpdateSomedayMaybeDto
        {
            Title = "Test",
            Description = "Test"
        };

        // Act
        var act = async () => await _service.UpdateAsync(999, dto);

        // Assert
        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task DeleteAsync_DeletesItem_WhenValid()
    {
        // Arrange
        var item = new SomedayMaybeItem
        {
            Title = "To Delete",
            CreatedAt = DateTime.UtcNow
        };
        _context.SomedayMaybeItems.Add(item);
        await _context.SaveChangesAsync();

        // Act
        await _service.DeleteAsync(item.Id);

        // Assert
        using var assertContext = _contextFactory.CreateDbContext();
        var deleted = await assertContext.SomedayMaybeItems.FindAsync(item.Id);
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
    public async Task CreateAsync_ValidDto_ReturnsCreatedItem()
    {
        // Arrange
        var dto = new UpdateSomedayMaybeDto
        {
            Title = "New Idea",
            Description = "Description of the idea",
            Category = "Learning",
            ReviewDate = DateTime.UtcNow.AddDays(30)
        };

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().BeGreaterThan(0);
        result.Title.Should().Be("New Idea");
        result.Description.Should().Be("Description of the idea");
        result.Category.Should().Be("Learning");
        result.ReviewDate.Should().NotBeNull();

        // Verify database state with fresh context
        using var assertContext = _contextFactory.CreateDbContext();
        var created = await assertContext.SomedayMaybeItems.FindAsync(result.Id);
        created.Should().NotBeNull();
        created!.Title.Should().Be("New Idea");
        created.Description.Should().Be("Description of the idea");
        created.Category.Should().Be("Learning");
    }

    [Fact]
    public async Task CreateAsync_MinimalDto_ReturnsItemWithDefaults()
    {
        // Arrange - only required field
        var dto = new UpdateSomedayMaybeDto
        {
            Title = "Simple Idea"
        };

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().BeGreaterThan(0);
        result.Title.Should().Be("Simple Idea");
        result.Description.Should().BeNull();
        result.Category.Should().BeNull();
        result.ReviewDate.Should().BeNull();
        result.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task ConvertToActionAsync_CreatesAction_AndDeletesItem()
    {
        // Arrange
        var item = new SomedayMaybeItem
        {
            Title = "Someday Item",
            Description = "Someday Description",
            Category = "Travel",
            CreatedAt = DateTime.UtcNow
        };
        _context.SomedayMaybeItems.Add(item);
        await _context.SaveChangesAsync();

        var context = TestDataBuilder.CreateContext("computer");
        _context.Contexts.Add(context);
        await _context.SaveChangesAsync();

        var convertDto = new ConvertSomedayMaybeToActionDto
        {
            ContextId = context.Id,
            IsNextAction = true,
            Priority = Priority.High,
            EnergyLevel = EnergyLevel.Medium,
            EstimatedMinutes = 30
        };

        var expectedAction = new ActionItemDto
        {
            Id = 100,
            Title = "Someday Item",
            Description = "Someday Description",
            ContextId = context.Id,
            IsNextAction = true,
            Priority = Priority.High,
            EnergyLevel = EnergyLevel.Medium,
            EstimatedMinutes = 30,
            Status = ActionItemStatus.Active
        };

        _actionServiceMock
            .Setup(x => x.CreateAsync(It.Is<ActionItemDto>(a =>
                a.Title == "Someday Item" &&
                a.Description == "Someday Description" &&
                a.ContextId == context.Id &&
                a.IsNextAction == true &&
                a.Priority == Priority.High)))
            .ReturnsAsync(expectedAction);

        // Act
        var result = await _service.ConvertToActionAsync(item.Id, convertDto);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(100);
        result.Title.Should().Be("Someday Item");
        result.Description.Should().Be("Someday Description");

        using var assertContext = _contextFactory.CreateDbContext();
        var deletedItem = await assertContext.SomedayMaybeItems.FindAsync(item.Id);
        deletedItem.Should().BeNull();

        _actionServiceMock.Verify(x => x.CreateAsync(It.IsAny<ActionItemDto>()), Times.Once);
    }

    [Fact]
    public async Task ConvertToActionAsync_ThrowsException_WhenItemNotFound()
    {
        // Arrange
        var convertDto = new ConvertSomedayMaybeToActionDto
        {
            ContextId = 1
        };

        // Act
        var act = async () => await _service.ConvertToActionAsync(999, convertDto);

        // Assert
        await act.Should().ThrowAsync<EntityNotFoundException>();
        _actionServiceMock.Verify(x => x.CreateAsync(It.IsAny<ActionItemDto>()), Times.Never);
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
