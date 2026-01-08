# Why Tests Need Fresh Contexts

Reference doc explaining the IDbContextFactory change tracker behavior. **For practical testing patterns, use the `writing-tests` skill.**

## Test Infrastructure

Tests use **Testcontainers PostgreSQL** for production parity. The container is shared across tests and reused between test runs for speed. Each test runs in a transaction that gets rolled back, providing isolation without the overhead of recreating the database.

## The Problem

When testing with `IDbContextFactory`, this common pattern fails:

```csharp
// Arrange - add entity to test context
_context.Items.Add(item);
await _context.SaveChangesAsync();

// Act - service creates NEW context, deletes entity
await _service.DeleteAsync(1);

// Assert - FAILS! Returns the entity even though it's deleted
var result = await _context.Items.FindAsync(1);
result.Should().BeNull(); // ❌ Actually returns the entity
```

## Why It Happens

`FindAsync` checks the **change tracker first**, not the database:

1. Test adds entity to `_context` → entity tracked in `_context`'s change tracker
2. Service creates new context via factory, deletes entity, saves
3. Entity deleted from database, but `_context`'s change tracker still has it
4. `FindAsync` finds tracked entity → returns it without querying database

This is actually correct behavior matching production - each request gets a fresh context.

## The Solution

Use a fresh context for assertions:

```csharp
// Assert
using var assertContext = _contextFactory.CreateDbContext();
var result = await assertContext.Items.FindAsync(1);
result.Should().BeNull(); // ✅ Queries database, returns null
```

Or clear the change tracker (less realistic but works):

```csharp
_context.ChangeTracker.Clear();
var result = await _context.Items.FindAsync(1);
```

## References

- [Microsoft: Testing with the database](https://learn.microsoft.com/en-us/ef/core/testing/testing-with-the-database#tests-which-modify-data)
- [EF Core FindAsync behavior](https://learn.microsoft.com/en-us/ef/core/change-tracking/entity-entries#find-and-findasync)
