using FluentAssertions;
using GTDApp.Features.Inbox;
using GTDApp.Features.Inbox.Store;

namespace GTDApp.Tests.Features.Inbox.Store;

/// <summary>
/// Unit tests for Fluxor InboxReducers.
/// Reducers are pure functions: given a state and action, they return a new state.
/// </summary>
public class InboxReducersTests
{
    // ═══════════════════════════════════════════════════════════════════════════════
    // LoadInbox Tests
    // ═══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void ReduceLoadInbox_SetsIsLoadingTrue()
    {
        // Arrange
        var state = new InboxState();

        // Act
        var newState = InboxReducers.ReduceLoadInbox(state, new LoadInboxAction());

        // Assert
        newState.IsLoading.Should().BeTrue();
        newState.Error.Should().BeNull();
    }

    [Fact]
    public void ReduceLoadInboxSuccess_SetsItemsAndCount()
    {
        // Arrange
        var state = new InboxState { IsLoading = true };
        var items = new List<InboxItemDto>
        {
            new() { Id = 1, Title = "Test 1" },
            new() { Id = 2, Title = "Test 2" }
        };

        // Act
        var newState = InboxReducers.ReduceLoadInboxSuccess(
            state, new LoadInboxSuccessAction(items, 2));

        // Assert
        newState.Items.Should().HaveCount(2);
        newState.UnprocessedCount.Should().Be(2);
        newState.IsLoading.Should().BeFalse();
        newState.HasLoaded.Should().BeTrue();
        newState.Error.Should().BeNull();
    }

    [Fact]
    public void ReduceLoadInboxFailure_SetsError()
    {
        // Arrange
        var state = new InboxState { IsLoading = true };

        // Act
        var newState = InboxReducers.ReduceLoadInboxFailure(
            state, new LoadInboxFailureAction("Database error"));

        // Assert
        newState.IsLoading.Should().BeFalse();
        newState.HasLoaded.Should().BeTrue();
        newState.Error.Should().Be("Database error");
    }

    // ═══════════════════════════════════════════════════════════════════════════════
    // CreateInboxItem Tests
    // ═══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void ReduceCreateInboxItemSuccess_AddsItemAndIncrementsCount()
    {
        // Arrange
        var existingItems = new List<InboxItemDto>
        {
            new() { Id = 1, Title = "Existing" }
        };
        var state = new InboxState { Items = existingItems, UnprocessedCount = 1 };
        var newItem = new InboxItemDto { Id = 2, Title = "New Item" };

        // Act
        var newState = InboxReducers.ReduceCreateInboxItemSuccess(
            state, new CreateInboxItemSuccessAction(newItem));

        // Assert
        newState.Items.Should().HaveCount(2);
        newState.Items.First().Title.Should().Be("New Item"); // Prepended
        newState.UnprocessedCount.Should().Be(2);
    }

    [Fact]
    public void ReduceCreateInboxItemFailure_SetsError()
    {
        // Arrange
        var state = new InboxState();

        // Act
        var newState = InboxReducers.ReduceCreateInboxItemFailure(
            state, new CreateInboxItemFailureAction("Validation failed"));

        // Assert
        newState.Error.Should().Be("Validation failed");
    }

    // ═══════════════════════════════════════════════════════════════════════════════
    // DeleteInboxItem Tests
    // ═══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void ReduceDeleteInboxItemSuccess_RemovesItemAndDecrementsCount()
    {
        // Arrange
        var items = new List<InboxItemDto>
        {
            new() { Id = 1, Title = "Keep" },
            new() { Id = 2, Title = "Delete" },
            new() { Id = 3, Title = "Keep Too" }
        };
        var state = new InboxState { Items = items, UnprocessedCount = 3 };

        // Act
        var newState = InboxReducers.ReduceDeleteInboxItemSuccess(
            state, new DeleteInboxItemSuccessAction(2));

        // Assert
        newState.Items.Should().HaveCount(2);
        newState.Items.Should().NotContain(i => i.Id == 2);
        newState.UnprocessedCount.Should().Be(2);
    }

    [Fact]
    public void ReduceDeleteInboxItemSuccess_DoesNotGoNegative()
    {
        // Arrange
        var state = new InboxState { Items = Array.Empty<InboxItemDto>(), UnprocessedCount = 0 };

        // Act
        var newState = InboxReducers.ReduceDeleteInboxItemSuccess(
            state, new DeleteInboxItemSuccessAction(999));

        // Assert
        newState.UnprocessedCount.Should().Be(0); // Not -1
    }

    // ═══════════════════════════════════════════════════════════════════════════════
    // InboxItemProcessed Tests (from Processing feature)
    // ═══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void ReduceInboxItemProcessed_RemovesItemAndDecrementsCount()
    {
        // Arrange
        var items = new List<InboxItemDto>
        {
            new() { Id = 1, Title = "Process this" },
            new() { Id = 2, Title = "Keep" }
        };
        var state = new InboxState { Items = items, UnprocessedCount = 2 };

        // Act
        var newState = InboxReducers.ReduceInboxItemProcessed(
            state, new InboxItemProcessedAction(1));

        // Assert
        newState.Items.Should().HaveCount(1);
        newState.Items.Single().Id.Should().Be(2);
        newState.UnprocessedCount.Should().Be(1);
    }

    // ═══════════════════════════════════════════════════════════════════════════════
    // Immutability Tests
    // ═══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Reducers_DoNotMutateOriginalState()
    {
        // Arrange
        var originalItems = new List<InboxItemDto> { new() { Id = 1, Title = "Original" } };
        var originalState = new InboxState
        {
            Items = originalItems,
            UnprocessedCount = 1,
            IsLoading = false,
            HasLoaded = true
        };

        // Act - perform multiple operations
        var afterLoad = InboxReducers.ReduceLoadInbox(originalState, new LoadInboxAction());
        var afterCreate = InboxReducers.ReduceCreateInboxItemSuccess(
            originalState, new CreateInboxItemSuccessAction(new InboxItemDto { Id = 2, Title = "New" }));

        // Assert - original state unchanged
        originalState.IsLoading.Should().BeFalse();
        originalState.Items.Should().HaveCount(1);
        originalState.UnprocessedCount.Should().Be(1);

        // New states are different
        afterLoad.IsLoading.Should().BeTrue();
        afterCreate.Items.Should().HaveCount(2);
    }
}
