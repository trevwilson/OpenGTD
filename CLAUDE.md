## Product Vision

This GTD app aims to be a **universal inbox** - a frictionless capture point for thoughts, tasks, and information from any source. The guiding principle: if a user thinks "I wish I could add items via X", it should already be possible.

## When to Read Other Docs

| Task | Read |
|------|------|
| Inbox capture, integrations, connectors | `docs/INBOX_VISION.md` |
| Architectural decisions, technology adoption | `docs/ARCHITECTURE_PRINCIPLES.md` |
| Writing unit/component tests | Use the `writing-tests` skill |
| IDbContextFactory testing patterns | `docs/TESTING.md` |

## Best Practices

### External Library Documentation

When implementing features using external libraries (Blazor components, NuGet packages, etc.), use Context7 MCP to check current documentation before writing code. Training data may be outdated.

### Bead Workflow

Don't close a bead (used for task tracking) until just before you commit the changes that complete it. This ensures user approval that the required work is actually done.

### "Owner vs Consumer" Principle

When deciding where code lives, identify the owner (the authority that produces, manages, or is the source of truth) versus consumers. Code always lives with its owner. Consumers import/reference/subscribe to it.

### Hot Reload

When working on frontend components, the app is likely running under `dotnet watch` with hot reload. Command line builds may fail, but chrome devtools tooling should work.

### Local Development

Check `src/GTDApp/Properties/launchSettings.json` for the `applicationUrl` port. Key routes: `/next-actions`, `/tasks`, `/inbox`, `/process`, `/projects`, `/contexts`, `/someday-maybe`, `/weekly-review`.

### Razor Imports Structure

Root `_Imports.razor` at `src/GTDApp/` contains all common imports. Child `_Imports.razor` files only contain area-specific additions. If a component renders as a raw HTML tag, verify it's imported in the root `_Imports.razor`.

### Keyboard-First UI: Alt+Key Modifier Pattern

The processing page (`/process`) uses **Alt+key modifiers** for all keyboard shortcuts (e.g., Alt+C for Context). Implementation: `processing-keyboard.js` intercepts keydown, invokes `[JSInvokable] HandleKeyPress`. Press `?` for help overlay. Follow this pattern when adding shortcuts.

## Build and Test Commands

```bash
# Build
dotnet build

# Run app (auto-applies migrations)
dotnet run --project src/GTDApp

# Run all tests (~6s for 368 tests) - uses TUnit, not xUnit
dotnet test --project tests/GTDApp.Tests

# Run single test class
dotnet test --project tests/GTDApp.Tests --treenode-filter "/*/*/InboxServiceTests/*"

# Run E2E tests (Playwright)
dotnet test --project tests/GTDApp.E2E
```

**TUnit differences from xUnit:** `[Test]` not `[Fact]`, `[Arguments]` not `[InlineData]`, `[Property]` not `[Trait]`.

## Architecture Overview

**Vertical Slice Architecture (VSA)** .NET 10 Blazor Server app implementing GTD methodology.

### Project Structure

```
src/GTDApp/
├── Features/              # Feature folders (each slice self-contained)
│   ├── Actions/           # Entity, DTOs, Service, Configuration, UI/
│   ├── Contexts/          # (same pattern for all features)
│   ├── Inbox/
│   ├── Processing/
│   ├── Projects/
│   ├── Reference/
│   ├── SomedayMaybe/
│   ├── WeeklyReview/
│   ├── Admin/
│   └── Attachments/
├── Shared/                # BaseEntity, Priority, Exceptions, Persistence
├── Infrastructure/        # DI setup, migrations
└── Web/                   # Program.cs, Components, Middleware
```

### Namespace Conventions

- `GTDApp.Features.{FeatureName}` - All feature code
- `GTDApp.Features.{FeatureName}.UI` - Razor components
- `GTDApp.Shared` / `GTDApp.Shared.Persistence` - Shared types
- `GTDApp.Infrastructure` - DI registration

### Critical Pattern: IDbContextFactory

**All services must use `IDbContextFactory<GTDDbContext>`**, not direct DbContext injection. Required for Blazor Server because SignalR connections persist across requests.

```csharp
public class MyService : IMyService
{
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;

    public async Task DoSomethingAsync()
    {
        using var context = _contextFactory.CreateDbContext();
        // ... operations
        await context.SaveChangesAsync();
    }
}
```

### Service Pattern

- Interface and implementation in same feature folder
- Services registered as scoped in `Infrastructure/DependencyInjection.cs`
- **No repository pattern** - DbContext already implements Repository + Unit of Work
- Features can reference other features

### State Management: OnChange Events

Services expose `event Func<Task>? OnChange` for cross-component updates. Components subscribe in `OnInitializedAsync` and unsubscribe in `Dispose`. See `InboxService.cs` and `InboxPage.razor` for the pattern.

Key points:
- Always unsubscribe in `Dispose()` to prevent memory leaks
- Use `await InvokeAsync(StateHasChanged)` when updating from event handlers

### GTD Processing Flow

```
InboxItem → Process → ActionItem | Project | SomedayMaybeItem | ReferenceItem | Delete
```

## Testing Requirements

**All new service methods MUST have unit tests.** Use the `writing-tests` skill for detailed patterns.

Tests mirror the feature structure in `tests/GTDApp.Tests/Features/`.

### Quick Reference

- **Test helpers**: `TestDataBuilder`, `TestDbContextFactory.CreateInMemoryContext()`, `TestDbContextFactory.CreateFactory()`
- **Write assertions**: Use fresh context from factory (see `docs/TESTING.md`)
- **bUnit gotcha**: Generic component type parameter and EventCallback type must have matching nullability

## Technology Stack

.NET 10, Blazor Server, EF Core 10, SQLite, Serilog, TUnit, bUnit, Moq, FluentAssertions, MSTest/Playwright (E2E)

## Error Handling

- `EntityNotFoundException` for not-found scenarios (throws from services)
- `ErrorBoundary` components for Blazor UI errors
- Global exception handling middleware for HTTP requests

## Logging

```csharp
_logger.LogInformation("Operation with ID: {Id}", id);
_logger.LogError(ex, "Error: {Message}", ex.Message);
```

## What NOT to Do

- **Don't inject DbContext directly** - Use IDbContextFactory
- **Don't implement repository pattern** - DbContext already provides it
- **Don't create long-lived DbContext instances** - One per operation
- **Don't put truly shared code in features** - Only Priority and BaseEntity go in Shared
