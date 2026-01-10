using GTDApp.Features.Reference;
using GTDApp.Shared.Exceptions;
using GTDApp.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GTDApp.Tests.Features.Reference;

/// <summary>
/// Unit tests for ReferenceService.
/// </summary>
public class ReferenceServiceTests : ServiceTestBase
{
    private Mock<ILogger<ReferenceService>> _loggerMock = null!;
    private ReferenceService _service = null!;

    [Before(Test)]
    public void SetUpMocks()
    {
        _loggerMock = new Mock<ILogger<ReferenceService>>();
        _service = new ReferenceService(ContextFactory, _loggerMock.Object);
    }

    #region GetAllAsync Tests

    [Test]
    public async Task GetAllAsync_ReturnsAllItems()
    {
        // Arrange
        var item1 = new ReferenceItem { Title = "Item 1", FilePath = "https://example.com/1", CreatedAt = DateTime.UtcNow };
        var item2 = new ReferenceItem { Title = "Item 2", FilePath = "https://example.com/2", CreatedAt = DateTime.UtcNow };
        Context.ReferenceItems.AddRange(item1, item2);
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(i => i.Title == "Item 1");
        result.Should().Contain(i => i.Title == "Item 2");
    }

    [Test]
    public async Task GetAllAsync_FiltersByTag()
    {
        // Arrange - use unique tag names to avoid conflicts with parallel tests
        var testId = Guid.NewGuid().ToString("N")[..8];
        var recipesTag = $"recipes-{testId}";
        var tag1 = new Tag { Name = recipesTag };
        var tag2 = new Tag { Name = $"documentation-{testId}" };
        Context.Tags.AddRange(tag1, tag2);
        await Context.SaveChangesAsync();

        var item1 = new ReferenceItem { Title = "Recipe 1", CreatedAt = DateTime.UtcNow };
        var item2 = new ReferenceItem { Title = "Doc 1", CreatedAt = DateTime.UtcNow };
        var item3 = new ReferenceItem { Title = "Recipe 2", CreatedAt = DateTime.UtcNow };
        Context.ReferenceItems.AddRange(item1, item2, item3);
        await Context.SaveChangesAsync();

        Context.ReferenceTags.AddRange(
            new ReferenceTag { ReferenceItemId = item1.Id, TagId = tag1.Id },
            new ReferenceTag { ReferenceItemId = item2.Id, TagId = tag2.Id },
            new ReferenceTag { ReferenceItemId = item3.Id, TagId = tag1.Id }
        );
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync(tagFilter: recipesTag);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(i => i.Title == "Recipe 1");
        result.Should().Contain(i => i.Title == "Recipe 2");
        result.Should().NotContain(i => i.Title == "Doc 1");
    }

    [Test]
    public async Task GetAllAsync_FiltersBySearchText_InTitle()
    {
        // Arrange
        var item1 = new ReferenceItem { Title = "Italian Pasta Recipe", CreatedAt = DateTime.UtcNow };
        var item2 = new ReferenceItem { Title = "French Cooking Guide", CreatedAt = DateTime.UtcNow };
        var item3 = new ReferenceItem { Title = "Japanese Cuisine", CreatedAt = DateTime.UtcNow };
        Context.ReferenceItems.AddRange(item1, item2, item3);
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync(searchText: "pasta");

        // Assert
        result.Should().HaveCount(1);
        result[0].Title.Should().Be("Italian Pasta Recipe");
    }

    [Test]
    public async Task GetAllAsync_FiltersBySearchText_InDescription()
    {
        // Arrange
        var item1 = new ReferenceItem { Title = "Recipe 1", Description = "A delicious pasta dish", CreatedAt = DateTime.UtcNow };
        var item2 = new ReferenceItem { Title = "Recipe 2", Description = "A tasty salad", CreatedAt = DateTime.UtcNow };
        Context.ReferenceItems.AddRange(item1, item2);
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync(searchText: "pasta");

        // Assert
        result.Should().HaveCount(1);
        result[0].Title.Should().Be("Recipe 1");
    }

    [Test]
    public async Task GetAllAsync_FiltersBySearchText_InTags()
    {
        // Arrange - use unique tag names to avoid conflicts with parallel tests
        var testId = Guid.NewGuid().ToString("N")[..8];
        var tagName = $"italian-cuisine-{testId}";
        var tag = new Tag { Name = tagName };
        Context.Tags.Add(tag);
        await Context.SaveChangesAsync();

        var item1 = new ReferenceItem { Title = "Recipe 1", CreatedAt = DateTime.UtcNow };
        var item2 = new ReferenceItem { Title = "Recipe 2", CreatedAt = DateTime.UtcNow };
        Context.ReferenceItems.AddRange(item1, item2);
        await Context.SaveChangesAsync();

        Context.ReferenceTags.Add(new ReferenceTag { ReferenceItemId = item1.Id, TagId = tag.Id });
        await Context.SaveChangesAsync();

        // Act - search for the unique tag name prefix
        var result = await _service.GetAllAsync(searchText: tagName[..7]);

        // Assert
        result.Should().HaveCount(1);
        result[0].Title.Should().Be("Recipe 1");
    }

    [Test]
    public async Task GetAllAsync_OrdersByModifiedDateDescending()
    {
        // Arrange - use ModifiedAt for all items to avoid null coalesce issues in InMemory
        var now = DateTime.UtcNow;
        var item1 = new ReferenceItem { Title = "Oldest", CreatedAt = now.AddDays(-10), ModifiedAt = now.AddDays(-10) };
        var item2 = new ReferenceItem { Title = "Middle", CreatedAt = now.AddDays(-5), ModifiedAt = now.AddDays(-5) };
        var item3 = new ReferenceItem { Title = "Newest", CreatedAt = now.AddDays(-1), ModifiedAt = now.AddDays(-1) };
        Context.ReferenceItems.AddRange(item1, item2, item3);
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        result.Should().HaveCount(3);
        result[0].Title.Should().Be("Newest");  // Most recent
        result[1].Title.Should().Be("Middle");
        result[2].Title.Should().Be("Oldest");
    }

    [Test]
    public async Task GetAllAsync_ReturnsTagsWithItems()
    {
        // Arrange - use unique tag names to avoid conflicts with parallel tests
        var testId = Guid.NewGuid().ToString("N")[..8];
        var cookingTag = $"cooking-{testId}";
        var italianTag = $"italian-{testId}";
        var tag1 = new Tag { Name = cookingTag };
        var tag2 = new Tag { Name = italianTag };
        Context.Tags.AddRange(tag1, tag2);
        await Context.SaveChangesAsync();

        var item = new ReferenceItem { Title = "Recipe", CreatedAt = DateTime.UtcNow };
        Context.ReferenceItems.Add(item);
        await Context.SaveChangesAsync();

        Context.ReferenceTags.AddRange(
            new ReferenceTag { ReferenceItemId = item.Id, TagId = tag1.Id },
            new ReferenceTag { ReferenceItemId = item.Id, TagId = tag2.Id }
        );
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        result.Should().HaveCount(1);
        result[0].Tags.Should().HaveCount(2);
        result[0].Tags.Should().Contain(cookingTag);
        result[0].Tags.Should().Contain(italianTag);
    }

    #endregion

    #region GetByIdAsync Tests

    [Test]
    public async Task GetByIdAsync_ReturnsItemWhenExists()
    {
        // Arrange - use unique tag names to avoid conflicts with parallel tests
        var testId = Guid.NewGuid().ToString("N")[..8];
        var tagName = $"test-tag-{testId}";
        var tag = new Tag { Name = tagName };
        Context.Tags.Add(tag);
        await Context.SaveChangesAsync();

        var item = new ReferenceItem
        {
            Title = "Test Reference",
            Description = "Test Description",
            FilePath = "https://example.com/doc",
            CreatedAt = DateTime.UtcNow
        };
        Context.ReferenceItems.Add(item);
        await Context.SaveChangesAsync();

        Context.ReferenceTags.Add(new ReferenceTag { ReferenceItemId = item.Id, TagId = tag.Id });
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetByIdAsync(item.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(item.Id);
        result.Title.Should().Be("Test Reference");
        result.Description.Should().Be("Test Description");
        result.FilePath.Should().Be("https://example.com/doc");
        result.Tags.Should().Contain(tagName);
    }

    [Test]
    public async Task GetByIdAsync_ReturnsNullWhenNotExists()
    {
        // Act
        var result = await _service.GetByIdAsync(Guid.NewGuid());

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region CreateAsync Tests

    [Test]
    public async Task CreateAsync_CreatesItemWithTags()
    {
        // Arrange - use unique tag names to avoid conflicts with parallel tests
        var testId = Guid.NewGuid().ToString("N")[..8];
        var tag1Name = $"tag1-{testId}";
        var tag2Name = $"tag2-{testId}";
        var dto = new UpdateReferenceItemDto
        {
            Title = "New Reference",
            Description = "A new reference item",
            FilePath = "https://example.com/new",
            Tags = new List<string> { tag1Name, tag2Name }
        };

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().NotBe(Guid.Empty);
        result.Title.Should().Be("New Reference");
        result.Description.Should().Be("A new reference item");
        result.FilePath.Should().Be("https://example.com/new");
        result.Tags.Should().HaveCount(2);
        result.Tags.Should().Contain(tag1Name);
        result.Tags.Should().Contain(tag2Name);

        // Verify tags were created
        using var assertContext = ContextFactory.CreateDbContext();
        var tags = await assertContext.Tags.Where(t => t.Name == tag1Name || t.Name == tag2Name).ToListAsync();
        tags.Should().HaveCount(2);
    }

    [Test]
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

    [Test]
    public async Task CreateAsync_ReusesExistingTags()
    {
        // Arrange - use unique tag names to avoid conflicts with parallel tests
        var testId = Guid.NewGuid().ToString("N")[..8];
        var existingTagName = $"existing-{testId}";
        var newTagName = $"new-tag-{testId}";
        var existingTag = new Tag { Name = existingTagName };
        Context.Tags.Add(existingTag);
        await Context.SaveChangesAsync();

        var dto = new UpdateReferenceItemDto
        {
            Title = "Reference",
            Tags = new List<string> { existingTagName, newTagName }
        };

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Tags.Should().HaveCount(2);

        using var assertContext = ContextFactory.CreateDbContext();
        var tags = await assertContext.Tags.Where(t => t.Name == existingTagName || t.Name == newTagName).ToListAsync();
        tags.Should().HaveCount(2);  // Only 2 tags total, not 3
    }

    #endregion

    #region UpdateAsync Tests

    [Test]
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
        Context.ReferenceItems.Add(item);
        await Context.SaveChangesAsync();

        var dto = new UpdateReferenceItemDto
        {
            Title = "Updated",
            Description = "Updated Description",
            FilePath = "https://example.com/new"
        };

        // Act
        var result = await _service.UpdateAsync(item.Id, dto);

        // Assert
        result.Should().NotBeNull();
        result.Title.Should().Be("Updated");
        result.Description.Should().Be("Updated Description");
        result.FilePath.Should().Be("https://example.com/new");

        using var assertContext = ContextFactory.CreateDbContext();
        var updated = await assertContext.ReferenceItems.FindAsync(item.Id);
        updated!.Title.Should().Be("Updated");
    }

    [Test]
    public async Task UpdateAsync_SyncsTags_AddsNewRemovesOld()
    {
        // Arrange - use unique tag names to avoid conflicts with parallel tests
        var testId = Guid.NewGuid().ToString("N")[..8];
        var oldTagName = $"old-tag-{testId}";
        var keepTagName = $"keep-tag-{testId}";
        var newTagName = $"new-tag-{testId}";
        var tag1 = new Tag { Name = oldTagName };
        var tag2 = new Tag { Name = keepTagName };
        Context.Tags.AddRange(tag1, tag2);
        await Context.SaveChangesAsync();

        var item = new ReferenceItem { Title = "Reference", CreatedAt = DateTime.UtcNow };
        Context.ReferenceItems.Add(item);
        await Context.SaveChangesAsync();

        Context.ReferenceTags.AddRange(
            new ReferenceTag { ReferenceItemId = item.Id, TagId = tag1.Id },
            new ReferenceTag { ReferenceItemId = item.Id, TagId = tag2.Id }
        );
        await Context.SaveChangesAsync();

        var dto = new UpdateReferenceItemDto
        {
            Title = "Reference",
            Tags = new List<string> { keepTagName, newTagName }  // Remove old-tag, keep keep-tag, add new-tag
        };

        // Act
        var result = await _service.UpdateAsync(item.Id, dto);

        // Assert
        result.Tags.Should().HaveCount(2);
        result.Tags.Should().Contain(keepTagName);
        result.Tags.Should().Contain(newTagName);
        result.Tags.Should().NotContain(oldTagName);
    }

    [Test]
    public async Task UpdateAsync_ThrowsException_WhenNotFound()
    {
        // Arrange
        var dto = new UpdateReferenceItemDto { Title = "Test" };

        // Act
        var act = async () => await _service.UpdateAsync(Guid.NewGuid(), dto);

        // Assert
        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    #endregion

    #region DeleteAsync Tests

    [Test]
    public async Task DeleteAsync_DeletesItemAndTags()
    {
        // Arrange - use unique tag names to avoid conflicts with parallel tests
        var testId = Guid.NewGuid().ToString("N")[..8];
        var tagName = $"test-tag-{testId}";
        var tag = new Tag { Name = tagName };
        Context.Tags.Add(tag);
        await Context.SaveChangesAsync();

        var item = new ReferenceItem { Title = "To Delete", CreatedAt = DateTime.UtcNow };
        Context.ReferenceItems.Add(item);
        await Context.SaveChangesAsync();

        Context.ReferenceTags.Add(new ReferenceTag { ReferenceItemId = item.Id, TagId = tag.Id });
        await Context.SaveChangesAsync();

        // Act
        await _service.DeleteAsync(item.Id);

        // Assert
        using var assertContext = ContextFactory.CreateDbContext();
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

    [Test]
    public async Task DeleteAsync_ThrowsException_WhenNotFound()
    {
        // Act
        var act = async () => await _service.DeleteAsync(Guid.NewGuid());

        // Assert
        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    #endregion

    #region GetAllTagsAsync Tests

    [Test]
    public async Task GetAllTagsAsync_ReturnsAllTagsWithCounts()
    {
        // Arrange - use unique tag names to avoid conflicts with parallel tests
        var testId = Guid.NewGuid().ToString("N")[..8];
        var popularName = $"popular-{testId}";
        var rareName = $"rare-{testId}";
        var unusedName = $"unused-{testId}";
        var tag1 = new Tag { Name = popularName };
        var tag2 = new Tag { Name = rareName };
        var tag3 = new Tag { Name = unusedName };
        Context.Tags.AddRange(tag1, tag2, tag3);
        await Context.SaveChangesAsync();

        var item1 = new ReferenceItem { Title = "Item 1", CreatedAt = DateTime.UtcNow };
        var item2 = new ReferenceItem { Title = "Item 2", CreatedAt = DateTime.UtcNow };
        var item3 = new ReferenceItem { Title = "Item 3", CreatedAt = DateTime.UtcNow };
        Context.ReferenceItems.AddRange(item1, item2, item3);
        await Context.SaveChangesAsync();

        Context.ReferenceTags.AddRange(
            new ReferenceTag { ReferenceItemId = item1.Id, TagId = tag1.Id },
            new ReferenceTag { ReferenceItemId = item2.Id, TagId = tag1.Id },
            new ReferenceTag { ReferenceItemId = item3.Id, TagId = tag1.Id },
            new ReferenceTag { ReferenceItemId = item1.Id, TagId = tag2.Id }
        );
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllTagsAsync();

        // Assert - filter to just our test's tags since other tests may have created tags
        var ourTags = result.Where(t => t.Name.EndsWith(testId)).ToList();
        ourTags.Should().HaveCount(3);

        var popular = ourTags.First(t => t.Name == popularName);
        popular.ReferenceCount.Should().Be(3);

        var rare = ourTags.First(t => t.Name == rareName);
        rare.ReferenceCount.Should().Be(1);

        var unused = ourTags.First(t => t.Name == unusedName);
        unused.ReferenceCount.Should().Be(0);
    }

    [Test]
    public async Task GetAllTagsAsync_OrdersByNameAscending()
    {
        // Arrange - use unique tag names to avoid conflicts with parallel tests
        var testId = Guid.NewGuid().ToString("N")[..8];
        var zebraName = $"zebra-{testId}";
        var appleName = $"apple-{testId}";
        var mangoName = $"mango-{testId}";
        Context.Tags.AddRange(
            new Tag { Name = zebraName },
            new Tag { Name = appleName },
            new Tag { Name = mangoName }
        );
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllTagsAsync();

        // Assert - filter to just our test's tags and verify ordering
        var ourTags = result.Where(t => t.Name.EndsWith(testId)).ToList();
        ourTags.Should().HaveCount(3);
        ourTags[0].Name.Should().Be(appleName);
        ourTags[1].Name.Should().Be(mangoName);
        ourTags[2].Name.Should().Be(zebraName);
    }

    #endregion
}
