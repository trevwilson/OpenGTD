using GTDApp.Features.Reference;
using GTDApp.Shared.Exceptions;
using GTDApp.Shared.Persistence;
using GTDApp.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace GTDApp.Tests.Features.Reference;

/// <summary>
/// Unit tests for ReferenceService.
/// </summary>
public class ReferenceServiceTests : IDisposable
{
    private readonly string _databaseName;
    private readonly GTDDbContext _context;
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly Mock<ILogger<ReferenceService>> _loggerMock;
    private readonly ReferenceService _service;

    public ReferenceServiceTests()
    {
        _databaseName = Guid.NewGuid().ToString();
        _context = TestDbContextFactory.CreateInMemoryContext(_databaseName);
        _contextFactory = TestDbContextFactory.CreateFactory(_context, _databaseName);
        _loggerMock = new Mock<ILogger<ReferenceService>>();
        _service = new ReferenceService(_contextFactory, _loggerMock.Object);
    }

    #region GetAllAsync Tests

    [Fact]
    public async Task GetAllAsync_ReturnsAllItems()
    {
        // Arrange
        var item1 = new ReferenceItem { Title = "Item 1", FilePath = "https://example.com/1", CreatedAt = DateTime.UtcNow };
        var item2 = new ReferenceItem { Title = "Item 2", FilePath = "https://example.com/2", CreatedAt = DateTime.UtcNow };
        _context.ReferenceItems.AddRange(item1, item2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(i => i.Title == "Item 1");
        result.Should().Contain(i => i.Title == "Item 2");
    }

    [Fact]
    public async Task GetAllAsync_FiltersByTag()
    {
        // Arrange
        var tag1 = new Tag { Name = "recipes" };
        var tag2 = new Tag { Name = "documentation" };
        _context.Tags.AddRange(tag1, tag2);
        await _context.SaveChangesAsync();

        var item1 = new ReferenceItem { Title = "Recipe 1", CreatedAt = DateTime.UtcNow };
        var item2 = new ReferenceItem { Title = "Doc 1", CreatedAt = DateTime.UtcNow };
        var item3 = new ReferenceItem { Title = "Recipe 2", CreatedAt = DateTime.UtcNow };
        _context.ReferenceItems.AddRange(item1, item2, item3);
        await _context.SaveChangesAsync();

        _context.ReferenceTags.AddRange(
            new ReferenceTag { ReferenceItemId = item1.Id, TagId = tag1.Id },
            new ReferenceTag { ReferenceItemId = item2.Id, TagId = tag2.Id },
            new ReferenceTag { ReferenceItemId = item3.Id, TagId = tag1.Id }
        );
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync(tagFilter: "recipes");

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(i => i.Title == "Recipe 1");
        result.Should().Contain(i => i.Title == "Recipe 2");
        result.Should().NotContain(i => i.Title == "Doc 1");
    }

    [Fact]
    public async Task GetAllAsync_FiltersBySearchText_InTitle()
    {
        // Arrange
        var item1 = new ReferenceItem { Title = "Italian Pasta Recipe", CreatedAt = DateTime.UtcNow };
        var item2 = new ReferenceItem { Title = "French Cooking Guide", CreatedAt = DateTime.UtcNow };
        var item3 = new ReferenceItem { Title = "Japanese Cuisine", CreatedAt = DateTime.UtcNow };
        _context.ReferenceItems.AddRange(item1, item2, item3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync(searchText: "pasta");

        // Assert
        result.Should().HaveCount(1);
        result[0].Title.Should().Be("Italian Pasta Recipe");
    }

    [Fact]
    public async Task GetAllAsync_FiltersBySearchText_InDescription()
    {
        // Arrange
        var item1 = new ReferenceItem { Title = "Recipe 1", Description = "A delicious pasta dish", CreatedAt = DateTime.UtcNow };
        var item2 = new ReferenceItem { Title = "Recipe 2", Description = "A tasty salad", CreatedAt = DateTime.UtcNow };
        _context.ReferenceItems.AddRange(item1, item2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync(searchText: "pasta");

        // Assert
        result.Should().HaveCount(1);
        result[0].Title.Should().Be("Recipe 1");
    }

    [Fact]
    public async Task GetAllAsync_FiltersBySearchText_InTags()
    {
        // Arrange
        var tag = new Tag { Name = "italian-cuisine" };
        _context.Tags.Add(tag);
        await _context.SaveChangesAsync();

        var item1 = new ReferenceItem { Title = "Recipe 1", CreatedAt = DateTime.UtcNow };
        var item2 = new ReferenceItem { Title = "Recipe 2", CreatedAt = DateTime.UtcNow };
        _context.ReferenceItems.AddRange(item1, item2);
        await _context.SaveChangesAsync();

        _context.ReferenceTags.Add(new ReferenceTag { ReferenceItemId = item1.Id, TagId = tag.Id });
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync(searchText: "italian");

        // Assert
        result.Should().HaveCount(1);
        result[0].Title.Should().Be("Recipe 1");
    }

    [Fact]
    public async Task GetAllAsync_OrdersByModifiedDateDescending()
    {
        // Arrange - use ModifiedAt for all items to avoid null coalesce issues in InMemory
        var now = DateTime.UtcNow;
        var item1 = new ReferenceItem { Title = "Oldest", CreatedAt = now.AddDays(-10), ModifiedAt = now.AddDays(-10) };
        var item2 = new ReferenceItem { Title = "Middle", CreatedAt = now.AddDays(-5), ModifiedAt = now.AddDays(-5) };
        var item3 = new ReferenceItem { Title = "Newest", CreatedAt = now.AddDays(-1), ModifiedAt = now.AddDays(-1) };
        _context.ReferenceItems.AddRange(item1, item2, item3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        result.Should().HaveCount(3);
        result[0].Title.Should().Be("Newest");  // Most recent
        result[1].Title.Should().Be("Middle");
        result[2].Title.Should().Be("Oldest");
    }

    [Fact]
    public async Task GetAllAsync_ReturnsTagsWithItems()
    {
        // Arrange
        var tag1 = new Tag { Name = "cooking" };
        var tag2 = new Tag { Name = "italian" };
        _context.Tags.AddRange(tag1, tag2);
        await _context.SaveChangesAsync();

        var item = new ReferenceItem { Title = "Recipe", CreatedAt = DateTime.UtcNow };
        _context.ReferenceItems.Add(item);
        await _context.SaveChangesAsync();

        _context.ReferenceTags.AddRange(
            new ReferenceTag { ReferenceItemId = item.Id, TagId = tag1.Id },
            new ReferenceTag { ReferenceItemId = item.Id, TagId = tag2.Id }
        );
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        result.Should().HaveCount(1);
        result[0].Tags.Should().HaveCount(2);
        result[0].Tags.Should().Contain("cooking");
        result[0].Tags.Should().Contain("italian");
    }

    #endregion

    #region GetByIdAsync Tests

    [Fact]
    public async Task GetByIdAsync_ReturnsItemWhenExists()
    {
        // Arrange
        var tag = new Tag { Name = "test-tag" };
        _context.Tags.Add(tag);
        await _context.SaveChangesAsync();

        var item = new ReferenceItem
        {
            Title = "Test Reference",
            Description = "Test Description",
            FilePath = "https://example.com/doc",
            CreatedAt = DateTime.UtcNow
        };
        _context.ReferenceItems.Add(item);
        await _context.SaveChangesAsync();

        _context.ReferenceTags.Add(new ReferenceTag { ReferenceItemId = item.Id, TagId = tag.Id });
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByIdAsync(item.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(item.Id);
        result.Title.Should().Be("Test Reference");
        result.Description.Should().Be("Test Description");
        result.Url.Should().Be("https://example.com/doc");
        result.Tags.Should().Contain("test-tag");
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNullWhenNotExists()
    {
        // Act
        var result = await _service.GetByIdAsync(999);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region CreateAsync Tests

    [Fact]
    public async Task CreateAsync_CreatesItemWithTags()
    {
        // Arrange
        var dto = new UpdateReferenceItemDto
        {
            Title = "New Reference",
            Description = "A new reference item",
            Url = "https://example.com/new",
            Tags = new List<string> { "tag1", "tag2" }
        };

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().BeGreaterThan(0);
        result.Title.Should().Be("New Reference");
        result.Description.Should().Be("A new reference item");
        result.Url.Should().Be("https://example.com/new");
        result.Tags.Should().HaveCount(2);
        result.Tags.Should().Contain("tag1");
        result.Tags.Should().Contain("tag2");

        // Verify tags were created
        using var assertContext = _contextFactory.CreateDbContext();
        var tags = await assertContext.Tags.ToListAsync();
        tags.Should().Contain(t => t.Name == "tag1");
        tags.Should().Contain(t => t.Name == "tag2");
    }

    [Fact]
    public async Task CreateAsync_CreatesItemWithoutTags()
    {
        // Arrange
        var dto = new UpdateReferenceItemDto
        {
            Title = "Simple Reference"
        };

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();
        result.Title.Should().Be("Simple Reference");
        result.Tags.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateAsync_ReusesExistingTags()
    {
        // Arrange
        var existingTag = new Tag { Name = "existing" };
        _context.Tags.Add(existingTag);
        await _context.SaveChangesAsync();

        var dto = new UpdateReferenceItemDto
        {
            Title = "Reference",
            Tags = new List<string> { "existing", "new-tag" }
        };

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Tags.Should().HaveCount(2);

        using var assertContext = _contextFactory.CreateDbContext();
        var tags = await assertContext.Tags.ToListAsync();
        tags.Should().HaveCount(2);  // Only 2 tags total, not 3
    }

    #endregion

    #region UpdateAsync Tests

    [Fact]
    public async Task UpdateAsync_UpdatesItem()
    {
        // Arrange
        var item = new ReferenceItem
        {
            Title = "Original",
            Description = "Original Description",
            FilePath = "https://example.com/old",
            CreatedAt = DateTime.UtcNow
        };
        _context.ReferenceItems.Add(item);
        await _context.SaveChangesAsync();

        var dto = new UpdateReferenceItemDto
        {
            Title = "Updated",
            Description = "Updated Description",
            Url = "https://example.com/new"
        };

        // Act
        var result = await _service.UpdateAsync(item.Id, dto);

        // Assert
        result.Should().NotBeNull();
        result.Title.Should().Be("Updated");
        result.Description.Should().Be("Updated Description");
        result.Url.Should().Be("https://example.com/new");

        using var assertContext = _contextFactory.CreateDbContext();
        var updated = await assertContext.ReferenceItems.FindAsync(item.Id);
        updated!.Title.Should().Be("Updated");
    }

    [Fact]
    public async Task UpdateAsync_SyncsTags_AddsNewRemovesOld()
    {
        // Arrange
        var tag1 = new Tag { Name = "old-tag" };
        var tag2 = new Tag { Name = "keep-tag" };
        _context.Tags.AddRange(tag1, tag2);
        await _context.SaveChangesAsync();

        var item = new ReferenceItem { Title = "Reference", CreatedAt = DateTime.UtcNow };
        _context.ReferenceItems.Add(item);
        await _context.SaveChangesAsync();

        _context.ReferenceTags.AddRange(
            new ReferenceTag { ReferenceItemId = item.Id, TagId = tag1.Id },
            new ReferenceTag { ReferenceItemId = item.Id, TagId = tag2.Id }
        );
        await _context.SaveChangesAsync();

        var dto = new UpdateReferenceItemDto
        {
            Title = "Reference",
            Tags = new List<string> { "keep-tag", "new-tag" }  // Remove old-tag, keep keep-tag, add new-tag
        };

        // Act
        var result = await _service.UpdateAsync(item.Id, dto);

        // Assert
        result.Tags.Should().HaveCount(2);
        result.Tags.Should().Contain("keep-tag");
        result.Tags.Should().Contain("new-tag");
        result.Tags.Should().NotContain("old-tag");
    }

    [Fact]
    public async Task UpdateAsync_ThrowsException_WhenNotFound()
    {
        // Arrange
        var dto = new UpdateReferenceItemDto { Title = "Test" };

        // Act
        var act = async () => await _service.UpdateAsync(999, dto);

        // Assert
        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    #endregion

    #region DeleteAsync Tests

    [Fact]
    public async Task DeleteAsync_DeletesItemAndTags()
    {
        // Arrange
        var tag = new Tag { Name = "test-tag" };
        _context.Tags.Add(tag);
        await _context.SaveChangesAsync();

        var item = new ReferenceItem { Title = "To Delete", CreatedAt = DateTime.UtcNow };
        _context.ReferenceItems.Add(item);
        await _context.SaveChangesAsync();

        _context.ReferenceTags.Add(new ReferenceTag { ReferenceItemId = item.Id, TagId = tag.Id });
        await _context.SaveChangesAsync();

        // Act
        await _service.DeleteAsync(item.Id);

        // Assert
        using var assertContext = _contextFactory.CreateDbContext();
        var deleted = await assertContext.ReferenceItems.FindAsync(item.Id);
        deleted.Should().BeNull();

        var remainingTags = await assertContext.ReferenceTags
            .Where(rt => rt.ReferenceItemId == item.Id)
            .ToListAsync();
        remainingTags.Should().BeEmpty();

        // Tag itself should still exist (just the association is removed)
        var tagStillExists = await assertContext.Tags.FindAsync(tag.Id);
        tagStillExists.Should().NotBeNull();
    }

    [Fact]
    public async Task DeleteAsync_ThrowsException_WhenNotFound()
    {
        // Act
        var act = async () => await _service.DeleteAsync(999);

        // Assert
        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    #endregion

    #region GetAllTagsAsync Tests

    [Fact]
    public async Task GetAllTagsAsync_ReturnsAllTagsWithCounts()
    {
        // Arrange
        var tag1 = new Tag { Name = "popular" };
        var tag2 = new Tag { Name = "rare" };
        var tag3 = new Tag { Name = "unused" };
        _context.Tags.AddRange(tag1, tag2, tag3);
        await _context.SaveChangesAsync();

        var item1 = new ReferenceItem { Title = "Item 1", CreatedAt = DateTime.UtcNow };
        var item2 = new ReferenceItem { Title = "Item 2", CreatedAt = DateTime.UtcNow };
        var item3 = new ReferenceItem { Title = "Item 3", CreatedAt = DateTime.UtcNow };
        _context.ReferenceItems.AddRange(item1, item2, item3);
        await _context.SaveChangesAsync();

        _context.ReferenceTags.AddRange(
            new ReferenceTag { ReferenceItemId = item1.Id, TagId = tag1.Id },
            new ReferenceTag { ReferenceItemId = item2.Id, TagId = tag1.Id },
            new ReferenceTag { ReferenceItemId = item3.Id, TagId = tag1.Id },
            new ReferenceTag { ReferenceItemId = item1.Id, TagId = tag2.Id }
        );
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllTagsAsync();

        // Assert
        result.Should().HaveCount(3);

        var popular = result.First(t => t.Name == "popular");
        popular.ReferenceCount.Should().Be(3);

        var rare = result.First(t => t.Name == "rare");
        rare.ReferenceCount.Should().Be(1);

        var unused = result.First(t => t.Name == "unused");
        unused.ReferenceCount.Should().Be(0);
    }

    [Fact]
    public async Task GetAllTagsAsync_OrdersByNameAscending()
    {
        // Arrange
        _context.Tags.AddRange(
            new Tag { Name = "zebra" },
            new Tag { Name = "apple" },
            new Tag { Name = "mango" }
        );
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllTagsAsync();

        // Assert
        result.Should().HaveCount(3);
        result[0].Name.Should().Be("apple");
        result[1].Name.Should().Be("mango");
        result[2].Name.Should().Be("zebra");
    }

    #endregion

    public void Dispose()
    {
        _context.Dispose();
    }
}
