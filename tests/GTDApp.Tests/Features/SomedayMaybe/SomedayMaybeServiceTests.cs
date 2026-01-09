using GTDApp.Features.Actions;
using GTDApp.Features.SomedayMaybe;
using GTDApp.Shared;
using GTDApp.Shared.Exceptions;
using GTDApp.Tests.Helpers;
using Microsoft.Extensions.Logging;

namespace GTDApp.Tests.Features.SomedayMaybe;

/// <summary>
/// Unit tests for SomedayMaybeService.
/// </summary>
public class SomedayMaybeServiceTests : ServiceTestBase
{
    private Mock<ILogger<SomedayMaybeService>> _loggerMock = null!;
    private Mock<IActionService> _actionServiceMock = null!;
    private SomedayMaybeService _service = null!;

    [Before(Test)]
    public void SetUpMocks()
    {
        _loggerMock = new Mock<ILogger<SomedayMaybeService>>();
        _actionServiceMock = new Mock<IActionService>();
        _service = new SomedayMaybeService(ContextFactory, _loggerMock.Object, _actionServiceMock.Object);
    }

    [Test]
    public async Task GetAllAsync_ReturnsAllItems()
    {
        // Arrange
        var item1 = new SomedayMaybeItem { Title = "Item 1", Category = "Travel", CreatedAt = DateTime.UtcNow };
        var item2 = new SomedayMaybeItem { Title = "Item 2", Category = "Learning", CreatedAt = DateTime.UtcNow };
        var item3 = new SomedayMaybeItem { Title = "Item 3", CreatedAt = DateTime.UtcNow }; // No category

        Context.SomedayMaybeItems.AddRange(item1, item2, item3);
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        result.Should().HaveCount(3);
        result.Should().Contain(i => i.Title == "Item 1");
        result.Should().Contain(i => i.Title == "Item 2");
        result.Should().Contain(i => i.Title == "Item 3");
    }

    [Test]
    public async Task GetAllAsync_FiltersByCategory()
    {
        // Arrange
        var item1 = new SomedayMaybeItem { Title = "Item 1", Category = "Travel", CreatedAt = DateTime.UtcNow };
        var item2 = new SomedayMaybeItem { Title = "Item 2", Category = "Learning", CreatedAt = DateTime.UtcNow };
        var item3 = new SomedayMaybeItem { Title = "Item 3", Category = "Travel", CreatedAt = DateTime.UtcNow };

        Context.SomedayMaybeItems.AddRange(item1, item2, item3);
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync("Travel");

        // Assert
        result.Should().HaveCount(2);
        result.Should().OnlyContain(i => i.Category == "Travel");
        result.Should().Contain(i => i.Title == "Item 1");
        result.Should().Contain(i => i.Title == "Item 3");
    }

    [Test]
    public async Task GetAllAsync_OrdersByCategoryThenReviewDate()
    {
        // Arrange
        var item1 = new SomedayMaybeItem { Title = "A", Category = "Travel", ReviewDate = DateTime.UtcNow.AddDays(10), CreatedAt = DateTime.UtcNow };
        var item2 = new SomedayMaybeItem { Title = "B", Category = "Learning", ReviewDate = DateTime.UtcNow.AddDays(5), CreatedAt = DateTime.UtcNow };
        var item3 = new SomedayMaybeItem { Title = "C", Category = "Travel", ReviewDate = DateTime.UtcNow.AddDays(1), CreatedAt = DateTime.UtcNow };
        var item4 = new SomedayMaybeItem { Title = "D", CreatedAt = DateTime.UtcNow }; // No category

        Context.SomedayMaybeItems.AddRange(item4, item2, item3, item1);
        await Context.SaveChangesAsync();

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

    [Test]
    public async Task GetCategoriesAsync_ReturnsAllUniqueCategories()
    {
        // Arrange
        var item1 = new SomedayMaybeItem { Title = "Item 1", Category = "Travel", CreatedAt = DateTime.UtcNow };
        var item2 = new SomedayMaybeItem { Title = "Item 2", Category = "Learning", CreatedAt = DateTime.UtcNow };
        var item3 = new SomedayMaybeItem { Title = "Item 3", Category = "Travel", CreatedAt = DateTime.UtcNow };
        var item4 = new SomedayMaybeItem { Title = "Item 4", CreatedAt = DateTime.UtcNow }; // No category

        Context.SomedayMaybeItems.AddRange(item1, item2, item3, item4);
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetCategoriesAsync();

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain("Learning");
        result.Should().Contain("Travel");
        result.Should().BeInAscendingOrder();
    }

    [Test]
    public async Task GetCategoriesAsync_ReturnsEmptyListWhenNoCategories()
    {
        // Arrange
        var item1 = new SomedayMaybeItem { Title = "Item 1", CreatedAt = DateTime.UtcNow };
        var item2 = new SomedayMaybeItem { Title = "Item 2", CreatedAt = DateTime.UtcNow };

        Context.SomedayMaybeItems.AddRange(item1, item2);
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetCategoriesAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Test]
    public async Task GetItemsDueForReviewAsync_ReturnsOnlyItemsDueForReview()
    {
        // Arrange
        var today = DateTime.UtcNow.Date;
        var item1 = new SomedayMaybeItem { Title = "Overdue", ReviewDate = today.AddDays(-5), CreatedAt = DateTime.UtcNow };
        var item2 = new SomedayMaybeItem { Title = "Due Today", ReviewDate = today, CreatedAt = DateTime.UtcNow };
        var item3 = new SomedayMaybeItem { Title = "Due Soon", ReviewDate = today.AddDays(3), CreatedAt = DateTime.UtcNow }; // Future - should NOT be included
        var item4 = new SomedayMaybeItem { Title = "Future", ReviewDate = today.AddDays(10), CreatedAt = DateTime.UtcNow }; // Future - should NOT be included
        var item5 = new SomedayMaybeItem { Title = "No Review Date", CreatedAt = DateTime.UtcNow }; // No review date - should NOT be included

        Context.SomedayMaybeItems.AddRange(item1, item2, item3, item4, item5);
        await Context.SaveChangesAsync();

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

    [Test]
    public async Task GetItemsDueForReviewAsync_OrdersByReviewDate()
    {
        // Arrange
        var today = DateTime.UtcNow.Date;
        var item1 = new SomedayMaybeItem { Title = "Due Today", ReviewDate = today, CreatedAt = DateTime.UtcNow };
        var item2 = new SomedayMaybeItem { Title = "Overdue", ReviewDate = today.AddDays(-5), CreatedAt = DateTime.UtcNow };
        var item3 = new SomedayMaybeItem { Title = "Also Overdue", ReviewDate = today.AddDays(-2), CreatedAt = DateTime.UtcNow };

        Context.SomedayMaybeItems.AddRange(item1, item2, item3);
        await Context.SaveChangesAsync();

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

    [Test]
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
        Context.SomedayMaybeItems.Add(item);
        await Context.SaveChangesAsync();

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

    [Test]
    public async Task GetByIdAsync_ReturnsNullWhenNotExists()
    {
        // Act
        var result = await _service.GetByIdAsync(Guid.NewGuid());

        // Assert
        result.Should().BeNull();
    }

    [Test]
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
        Context.SomedayMaybeItems.Add(item);
        await Context.SaveChangesAsync();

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

        using var assertContext = ContextFactory.CreateDbContext();
        var updated = await assertContext.SomedayMaybeItems.FindAsync(item.Id);
        updated.Should().NotBeNull();
        updated!.Title.Should().Be("Updated Title");
        updated.Description.Should().Be("Updated Description");
        updated.Category.Should().Be("Updated Category");
    }

    [Test]
    public async Task UpdateAsync_ThrowsException_WhenNotFound()
    {
        // Arrange
        var dto = new UpdateSomedayMaybeDto
        {
            Title = "Test",
            Description = "Test"
        };

        // Act
        var act = async () => await _service.UpdateAsync(Guid.NewGuid(), dto);

        // Assert
        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Test]
    public async Task DeleteAsync_DeletesItem_WhenValid()
    {
        // Arrange
        var item = new SomedayMaybeItem
        {
            Title = "To Delete",
            CreatedAt = DateTime.UtcNow
        };
        Context.SomedayMaybeItems.Add(item);
        await Context.SaveChangesAsync();

        // Act
        await _service.DeleteAsync(item.Id);

        // Assert
        using var assertContext = ContextFactory.CreateDbContext();
        var deleted = await assertContext.SomedayMaybeItems.FindAsync(item.Id);
        deleted.Should().BeNull();
    }

    [Test]
    public async Task DeleteAsync_ThrowsException_WhenNotFound()
    {
        // Act
        var act = async () => await _service.DeleteAsync(Guid.NewGuid());

        // Assert
        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Test]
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
        result.Id.Should().NotBe(Guid.Empty);
        result.Title.Should().Be("New Idea");
        result.Description.Should().Be("Description of the idea");
        result.Category.Should().Be("Learning");
        result.ReviewDate.Should().NotBeNull();

        // Verify database state with fresh context
        using var assertContext = ContextFactory.CreateDbContext();
        var created = await assertContext.SomedayMaybeItems.FindAsync(result.Id);
        created.Should().NotBeNull();
        created!.Title.Should().Be("New Idea");
        created.Description.Should().Be("Description of the idea");
        created.Category.Should().Be("Learning");
    }

    [Test]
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
        result.Id.Should().NotBe(Guid.Empty);
        result.Title.Should().Be("Simple Idea");
        result.Description.Should().BeNull();
        result.Category.Should().BeNull();
        result.ReviewDate.Should().BeNull();
        result.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Test]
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
        Context.SomedayMaybeItems.Add(item);
        await Context.SaveChangesAsync();

        var context = TestDataBuilder.CreateContext("someday_convert_ctx");
        Context.Contexts.Add(context);
        await Context.SaveChangesAsync();

        var convertDto = new ConvertSomedayMaybeToActionDto
        {
            ContextId = context.Id,
            IsNextAction = true,
            Priority = Priority.High,
            EnergyLevel = EnergyLevel.Medium,
            EstimatedMinutes = 30
        };

        var expectedActionId = Guid.NewGuid();
        var expectedAction = new ActionItemDto
        {
            Id = expectedActionId,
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
        result.Id.Should().Be(expectedActionId);
        result.Title.Should().Be("Someday Item");
        result.Description.Should().Be("Someday Description");

        using var assertContext = ContextFactory.CreateDbContext();
        var deletedItem = await assertContext.SomedayMaybeItems.FindAsync(item.Id);
        deletedItem.Should().BeNull();

        _actionServiceMock.Verify(x => x.CreateAsync(It.IsAny<ActionItemDto>()), Times.Once);
    }

    [Test]
    public async Task ConvertToActionAsync_ThrowsException_WhenItemNotFound()
    {
        // Arrange
        var convertDto = new ConvertSomedayMaybeToActionDto
        {
            ContextId = Guid.NewGuid()
        };

        // Act
        var act = async () => await _service.ConvertToActionAsync(Guid.NewGuid(), convertDto);

        // Assert
        await act.Should().ThrowAsync<EntityNotFoundException>();
        _actionServiceMock.Verify(x => x.CreateAsync(It.IsAny<ActionItemDto>()), Times.Never);
    }
}
