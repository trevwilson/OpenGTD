using OpenGTD.Features.Contexts;
using OpenGTD.Shared.Exceptions;
using OpenGTD.Tests.Helpers;
using Microsoft.Extensions.Logging;
using GtdContext = OpenGTD.Features.Contexts.Context;

namespace OpenGTD.Tests.Features.Contexts;

/// <summary>
/// Unit tests for ContextService.
/// Uses unique context names per test to avoid unique constraint conflicts in parallel execution.
/// </summary>
public class ContextServiceTests : ServiceTestBase
{
    private Mock<ILogger<ContextService>> _loggerMock = null!;
    private ContextService _service = null!;

    [Before(Test)]
    public void SetUpMocks()
    {
        _loggerMock = new Mock<ILogger<ContextService>>();
        _service = new ContextService(Context, _loggerMock.Object);
    }

    [Test]
    public async Task GetActiveContextsAsync_ReturnsOnlyActiveContexts()
    {
        // Arrange
        var activeContext1 = TestDataBuilder.CreateContext("active_only_1", isActive: true);
        var activeContext2 = TestDataBuilder.CreateContext("active_only_2", isActive: true);
        var inactiveContext = TestDataBuilder.CreateContext("active_only_inactive", isActive: false);

        Context.Contexts.AddRange(activeContext1, activeContext2, inactiveContext);
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetActiveContextsAsync();

        // Assert
        result.Should().HaveCount(2);
        result.Should().OnlyContain(c => c.IsActive);
        result.Should().Contain(c => c.Name == "active_only_1");
        result.Should().Contain(c => c.Name == "active_only_2");
        result.Should().NotContain(c => c.Name == "active_only_inactive");
    }

    [Test]
    public async Task GetActiveContextsAsync_ReturnsContextsOrderedBySortOrder()
    {
        // Arrange
        var context1 = TestDataBuilder.CreateContext("sort_c", isActive: true, sortOrder: 3);
        var context2 = TestDataBuilder.CreateContext("sort_a", isActive: true, sortOrder: 1);
        var context3 = TestDataBuilder.CreateContext("sort_b", isActive: true, sortOrder: 2);

        Context.Contexts.AddRange(context1, context2, context3);
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetActiveContextsAsync();

        // Assert
        result.Should().HaveCount(3);
        result[0].Name.Should().Be("sort_a");
        result[1].Name.Should().Be("sort_b");
        result[2].Name.Should().Be("sort_c");
    }

    [Test]
    public async Task GetActiveContextsAsync_ReturnsEmptyListWhenNoActiveContexts()
    {
        // Arrange
        var inactiveContext1 = TestDataBuilder.CreateContext("no_active_1", isActive: false);
        var inactiveContext2 = TestDataBuilder.CreateContext("no_active_2", isActive: false);

        Context.Contexts.AddRange(inactiveContext1, inactiveContext2);
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetActiveContextsAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Test]
    public async Task GetActiveContextsAsync_ReturnsEmptyListWhenNoContextsExist()
    {
        // Act
        var result = await _service.GetActiveContextsAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Test]
    public async Task GetAllAsync_ReturnsAllContexts_OrderedBySortOrder()
    {
        // Arrange
        var context1 = TestDataBuilder.CreateContext("all_c", isActive: true, sortOrder: 3);
        var context2 = TestDataBuilder.CreateContext("all_a", isActive: false, sortOrder: 1);
        var context3 = TestDataBuilder.CreateContext("all_b", isActive: true, sortOrder: 2);

        Context.Contexts.AddRange(context1, context2, context3);
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        result.Should().HaveCount(3);
        result[0].Name.Should().Be("all_a");
        result[1].Name.Should().Be("all_b");
        result[2].Name.Should().Be("all_c");
    }

    [Test]
    public async Task GetByIdAsync_ReturnsContext_WhenExists()
    {
        // Arrange
        var context = TestDataBuilder.CreateContext("getbyid_ctx");
        context.DisplayName = "@getbyid";
        context.Description = "GetById test context";
        Context.Contexts.Add(context);
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.GetByIdAsync(context.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(context.Id);
        result.Name.Should().Be("getbyid_ctx");
        result.DisplayName.Should().Be("@getbyid");
        result.Description.Should().Be("GetById test context");
    }

    [Test]
    public async Task GetByIdAsync_ReturnsNull_WhenNotFound()
    {
        // Act
        var result = await _service.GetByIdAsync(Guid.NewGuid());

        // Assert
        result.Should().BeNull();
    }

    [Test]
    public async Task CreateAsync_CreatesContext_WithAutoGeneratedDisplayName()
    {
        // Arrange
        var dto = new GtdContext
        {
            Name = "create_auto_disp",
            IsActive = true
        };

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be("create_auto_disp");
        result.DisplayName.Should().Be("@create_auto_disp");
        result.IsActive.Should().BeTrue();

        var assertContext = Context;
        var saved = await assertContext.Contexts.FindAsync(result.Id);
        saved.Should().NotBeNull();
        saved!.DisplayName.Should().Be("@create_auto_disp");
    }

    [Test]
    public async Task CreateAsync_CreatesContext_WithProvidedDisplayName()
    {
        // Arrange
        var dto = new GtdContext
        {
            Name = "create_prov_disp",
            DisplayName = "Custom Display Name",
            IsActive = true
        };

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.DisplayName.Should().Be("Custom Display Name");
    }

    [Test]
    public async Task CreateAsync_CreatesContext_WithAutoCalculatedSortOrder()
    {
        // Arrange
        var existingContext = TestDataBuilder.CreateContext("autosort_existing", sortOrder: 5);
        Context.Contexts.Add(existingContext);
        await Context.SaveChangesAsync();

        var dto = new GtdContext
        {
            Name = "autosort_new",
            IsActive = true
        };

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.SortOrder.Should().Be(6);

        var assertContext = Context;
        var saved = await assertContext.Contexts.FindAsync(result.Id);
        saved!.SortOrder.Should().Be(6);
    }

    [Test]
    public async Task CreateAsync_CreatesContext_WithProvidedSortOrder()
    {
        // Arrange
        var dto = new GtdContext
        {
            Name = "provsort_ctx",
            IsActive = true,
            SortOrder = 10
        };

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.SortOrder.Should().Be(10);
    }

    [Test]
    public async Task UpdateAsync_UpdatesContext_WhenValid()
    {
        // Arrange
        var context = TestDataBuilder.CreateContext("update_before");
        context.DisplayName = "@update_before";
        Context.Contexts.Add(context);
        await Context.SaveChangesAsync();

        var dto = new GtdContext
        {
            Name = "update_after",
            DisplayName = "@update_after",
            Description = "Updated description",
            Icon = "icon",
            IsActive = false,
            SortOrder = 5
        };

        // Act
        var result = await _service.UpdateAsync(context.Id, dto);

        // Assert
        result.Name.Should().Be("update_after");
        result.DisplayName.Should().Be("@update_after");
        result.Description.Should().Be("Updated description");
        result.Icon.Should().Be("icon");
        result.IsActive.Should().BeFalse();
        result.SortOrder.Should().Be(5);

        var assertContext = Context;
        var updated = await assertContext.Contexts.FindAsync(context.Id);
        updated!.Name.Should().Be("update_after");
        updated.DisplayName.Should().Be("@update_after");
    }

    [Test]
    public async Task UpdateAsync_ThrowsException_WhenNotFound()
    {
        // Arrange
        var dto = new GtdContext
        {
            Name = "notfound_update",
            IsActive = true
        };

        // Act
        var act = async () => await _service.UpdateAsync(Guid.NewGuid(), dto);

        // Assert
        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Test]
    public async Task UpdateAsync_AllowsSameName_ForSameContext()
    {
        // Arrange
        var context = TestDataBuilder.CreateContext("samename_ctx");
        context.DisplayName = "@samename";
        Context.Contexts.Add(context);
        await Context.SaveChangesAsync();

        var dto = new GtdContext
        {
            Name = "samename_ctx",
            DisplayName = "@samename",
            Description = "Updated description",
            IsActive = true
        };

        // Act
        var result = await _service.UpdateAsync(context.Id, dto);

        // Assert
        result.Name.Should().Be("samename_ctx");
        result.Description.Should().Be("Updated description");
    }

    [Test]
    public async Task DeleteAsync_DeletesContext_WhenValid()
    {
        // Arrange
        var context = TestDataBuilder.CreateContext("delete_ctx");
        Context.Contexts.Add(context);
        await Context.SaveChangesAsync();

        // Act
        await _service.DeleteAsync(context.Id);

        // Assert
        var assertContext = Context;
        var deleted = await assertContext.Contexts.FindAsync(context.Id);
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
    public async Task DeleteAsync_SetsActionItemContextToNull()
    {
        // Arrange
        var context = TestDataBuilder.CreateContext("delete_action_ctx");
        Context.Contexts.Add(context);
        await Context.SaveChangesAsync();

        var actionItem = TestDataBuilder.CreateActionItem("Test Action", contextId: context.Id);
        Context.ActionItems.Add(actionItem);
        await Context.SaveChangesAsync();

        // Act
        await _service.DeleteAsync(context.Id);

        // Assert
        var assertContext = Context;
        var action = await assertContext.ActionItems.FindAsync(actionItem.Id);
        action.Should().NotBeNull();
        action!.ContextId.Should().BeNull();
    }

}
