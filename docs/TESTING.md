# Testing Guidelines

This document covers testing best practices for the GTD App, with special focus on the `IDbContextFactory` pattern used in Blazor Server applications.

## Table of Contents

1. [IDbContextFactory Pattern and Testing](#idbcontextfactory-pattern-and-testing)
2. [Testing Write Operations](#testing-write-operations)
3. [Change Tracker Behavior](#change-tracker-behavior)
4. [Recommended Patterns](#recommended-patterns)

---

## IDbContextFactory Pattern and Testing

When using the `IDbContextFactory` pattern (recommended for Blazor Server), tests need special handling to verify database state correctly.

### The Problem

When a service creates a new context via the factory and performs operations, the test context's change tracker still has entities tracked from the test setup. When you call `FindAsync` on the test context, EF Core returns the tracked entity from the change tracker **without querying the database**.

**What happens:**

1. **Test Setup:** Test adds entity to `_context` and calls `SaveChangesAsync()`
   - Entity is saved to the in-memory database
   - Entity is also tracked in `_context`'s change tracker

2. **Service Operation:** Service creates a NEW context via factory, deletes the entity, saves
   - Entity is deleted from the shared in-memory database
   - But `_context`'s change tracker still has the entity tracked

3. **Test Assertion:** Test calls `_context.InboxItems.FindAsync(1)`
   - `FindAsync` **first checks the change tracker** (not the database)
   - Finds the tracked entity and returns it immediately
   - Never queries the database, so doesn't see the deletion

### Why This Happens

**Before (Direct DbContext Injection):**
- Test and service used the **same context instance**
- When service deleted an entity, it was removed from the shared change tracker
- Test's `FindAsync` would correctly return null

**After (IDbContextFactory Pattern):**
- Test and service use **different context instances**
- Each context has its own change tracker
- Service's deletion doesn't affect test context's change tracker

This is actually **good** - it matches production behavior where each HTTP request gets a new context!

---

## Testing Write Operations

### Recommended Solution: Use a Fresh Context for Assertions ✅

Create a new context from the factory for assertions - this matches production behavior:

```csharp
[Fact]
public async Task DeleteAsync_DeletesExistingItem()
{
    // Arrange
    var item = TestDataBuilder.CreateInboxItem(1, "To Delete");
    _context.InboxItems.Add(item);
    await _context.SaveChangesAsync();

    // Act
    await _service.DeleteAsync(1);

    // Assert
    // Use a fresh context to verify database state (matches production behavior)
    using var assertContext = _contextFactory.CreateDbContext();
    var deletedItem = await assertContext.InboxItems.FindAsync(1);
    deletedItem.Should().BeNull();
}
```

### Why This Is the Best Approach

1. **Matches production behavior** - Each HTTP request gets a new context, just like we're doing in the test
2. **No test-specific operations** - Uses the same factory pattern as production code
3. **Tests what users actually see** - Verifies what a new request would see, not what the test context's change tracker has
4. **Tests already have the factory** - `_contextFactory` is available in all test classes

### When to Use This Pattern

Use a fresh context from the factory when:
- Testing write operations (Create, Update, Delete, Complete)
- Verifying that entities were persisted or removed
- The service uses `IDbContextFactory` (creates new contexts)

---

## Change Tracker Behavior

### Understanding FindAsync

From Microsoft's documentation on `FindAsync`:

> "Find first checks if the entity is already tracked, and if so returns the entity immediately. A database query is only made if the entity is not tracked locally."

This is by design for performance - it avoids unnecessary database queries when the entity is already in memory. But in tests, we want to verify **database state**, not change tracker state.

### Alternative Approach: Clear Change Tracker

You can also clear the change tracker, but it's less realistic:

```csharp
_context.ChangeTracker.Clear();
var deletedItem = await _context.InboxItems.FindAsync(1);
```

**When to use:** If you need to verify multiple entities and want to avoid creating multiple contexts, but the fresh context approach is generally preferred.

**Note:** Microsoft explicitly documents `ChangeTracker.Clear()` as a valid pattern in their official testing examples. However, using a fresh context from the factory is preferable because it matches production behavior exactly.

---

## Recommended Patterns

### Pattern 1: Fresh Context for Assertions (✅ Recommended)

```csharp
[Fact]
public async Task UpdateAsync_UpdatesExistingItem()
{
    // Arrange
    var item = TestDataBuilder.CreateInboxItem(1, "Original");
    _context.InboxItems.Add(item);
    await _context.SaveChangesAsync();

    var updateDto = new UpdateDto { Title = "Updated" };

    // Act
    await _service.UpdateAsync(1, updateDto);

    // Assert - Use fresh context to verify database state
    using var assertContext = _contextFactory.CreateDbContext();
    var updatedItem = await assertContext.InboxItems.FindAsync(1);
    updatedItem.Should().NotBeNull();
    updatedItem.Title.Should().Be("Updated");
}
```

**Pros:**
- Matches production behavior exactly
- No test-specific operations
- Tests what a new HTTP request would see

**Cons:**
- Slightly more verbose (but worth it for realism)

### Pattern 2: Clear Change Tracker

```csharp
[Fact]
public async Task DeleteAsync_DeletesExistingItem()
{
    // Arrange
    var item = TestDataBuilder.CreateInboxItem(1, "To Delete");
    _context.InboxItems.Add(item);
    await _context.SaveChangesAsync();

    // Act
    await _service.DeleteAsync(1);

    // Assert - Clear change tracker to see database state
    _context.ChangeTracker.Clear();
    var deletedItem = await _context.InboxItems.FindAsync(1);
    deletedItem.Should().BeNull();
}
```

**Pros:**
- Simple, one-line fix
- Works for all test scenarios

**Cons:**
- Less realistic - requires test-specific operations
- Doesn't match production behavior (new contexts per request)

---

## Microsoft's Official Documentation

**Microsoft explicitly recommends these patterns!** See their official example:

[Testing against your production database system - Tests which modify data](https://learn.microsoft.com/en-us/ef/core/testing/testing-with-the-database#tests-which-modify-data)

Microsoft's example code:
```csharp
[Fact]
public async Task AddBlog()
{
    using var context = Fixture.CreateContext();
    context.Database.BeginTransaction();

    var controller = new BloggingController(context);
    await controller.AddBlog("Blog3", "http://blog3.com");

    context.ChangeTracker.Clear();  // ← Microsoft's example!

    var blog = await context.Blogs.SingleAsync(b => b.Name == "Blog3");
    Assert.Equal("http://blog3.com", blog.Url);
}
```

**Microsoft's explanation:**
> "After making the updates we want, we clear the context instance's change tracker with [ChangeTracker.Clear](https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.changetracking.changetracker.clear), to make sure we actually load the blog from the database below. We could use two context instances instead, but we'd then have to make sure the same transaction is used by both instances."

This is the recommended approach when you need to verify that changes were actually persisted to the database, rather than just checking the change tracker state.

---

## Why This Is Actually Good

This issue reveals that our tests were **too tightly coupled** to the change tracker behavior. The `IDbContextFactory` pattern forces us to test what actually matters: **the database state**, not the change tracker state.

In production:
- Each HTTP request gets a new context (via factory)
- Previous request's change tracker doesn't affect new requests
- This is exactly what we're now testing!

---

## Summary

**For testing write operations with IDbContextFactory:**

1. **Preferred:** Use a fresh context from the factory for assertions
   ```csharp
   using var assertContext = _contextFactory.CreateDbContext();
   var result = await assertContext.Entities.FindAsync(id);
   ```

2. **Alternative:** Clear the change tracker before assertions
   ```csharp
   _context.ChangeTracker.Clear();
   var result = await _context.Entities.FindAsync(id);
   ```

Both approaches are valid, but the fresh context approach is preferred because it matches production behavior exactly.

---

## References

- [Microsoft: Testing against your production database system](https://learn.microsoft.com/en-us/ef/core/testing/testing-with-the-database#tests-which-modify-data)
- [EF Core Change Tracking - FindAsync](https://learn.microsoft.com/en-us/ef/core/change-tracking/entity-entries#find-and-findasync)
- [EF Core Testing - In-Memory Provider](https://learn.microsoft.com/en-us/ef/core/testing/testing-without-the-database#in-memory-provider)
- [ASP.NET Core Blazor with EF Core](https://learn.microsoft.com/en-us/aspnet/core/blazor/blazor-ef-core)

