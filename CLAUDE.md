## Product Vision

This GTD app aims to be a **universal inbox** - a frictionless capture point for thoughts, tasks, and information from any source. The guiding principle: if a user thinks "I wish I could add items via X", it should already be possible.

When working on inbox capture, integrations, or connectors, read `docs/INBOX_VISION.md` for detailed guidance.

When evaluating architectural changes, technology adoption, or significant refactors, read `docs/ARCHITECTURE_PRINCIPLES.md` for decision-making guidelines.

## Best Practices

Don't close a bead (used for task tracking) until just before you commit the changes that complete it. This will ensure you get user approval that the required work is actually done.

Write TODO comments, especially when your work leads you to a realization about the project or code that isn't specifically related to what you're working on. Try to make these notes helpful for both humans and future AI agents, and bring them up to your current user when writing them so that they can decide how to address them and structure commits.

### "Owner vs Consumer" Principle for Code Placement

When deciding where code lives, identify the owner (the authority that produces, manages, or is the source of truth for something) versus consumers (code that uses or reacts to it). 

Code always lives with its owner. Consumers import/reference/subscribe to it — they don't pull it to their location just because they need it.

### Hot Reload

When working on frontend components, it's likely that the app is already running under "dotnet watch" and using hot reload. This means that running builds from the command line may fail, but you should be able to interact using your chrome devtools tooling

### Local Development

Check `src/GTDApp/Properties/launchSettings.json` for the `applicationUrl` port. Key routes include `/next-actions`, `/tasks`, `/inbox`, `/process`, `/projects`, `/contexts`, `/someday-maybe`, `/weekly-review`.

### Razor Imports Structure

The project uses a **root `_Imports.razor`** at `src/GTDApp/` containing all common imports. Child `_Imports.razor` files in `Features/` and `Web/Components/` only contain area-specific additions. This pattern:
- Eliminates duplication
- Ensures new shared components are available everywhere
- Cascades properly (Blazor imports flow to subfolders)

If a component renders as a raw HTML tag instead of being processed, verify it's imported in the root `_Imports.razor`.

### Keyboard-First UI: Alt+Key Modifier Pattern

The processing page (`/process`) uses **Alt+key modifiers** for all keyboard shortcuts (e.g., Alt+C for Context, Alt+Enter to confirm). This is an intentional architectural decision:

- **Why not plain keys?** Plain letter keys conflict with typing in filter inputs and text fields
- **Why Alt specifically?** Alt is rarely used by browsers, avoids Ctrl conflicts with system shortcuts
- **Implementation**: JS interop in `processing-keyboard.js` intercepts keydown, formats as "Alt+X", invokes `[JSInvokable] HandleKeyPress` on the Blazor component
- **Help overlay**: Press `?` to show all shortcuts (self-documenting UI)

When adding new keyboard shortcuts to processing, follow this pattern and update the help modal.

## Build and Test Commands

```bash
# Build
dotnet build

# Run the app (auto-applies migrations)
dotnet run --project src/GTDApp

# Run fast tests (skip slow component tests ~13s faster)
dotnet test --filter "Category!=Slow"

# Run all tests (use before commits/PRs)
dotnet test

# Run a single test file
dotnet test --filter "FullyQualifiedName~InboxServiceTests"

# Run a single test method
dotnet test --filter "FullyQualifiedName~InboxServiceTests.CreateAsync_ValidItem_ReturnsCreatedItem"
```

**Note:** Tests marked `[Trait("Category", "Slow")]` are component integration tests that render complex pages. Skip them during rapid iteration with `--filter "Category!=Slow"`.

## Architecture Overview

This is a **Vertical Slice Architecture (VSA)** .NET 10 Blazor Server application implementing Getting Things Done (GTD) methodology.

### Project Structure

```
src/GTDApp/
├── Features/              # Feature folders (each slice self-contained)
│   ├── Actions/           # Entity, DTOs, Service, Configuration, UI/
│   ├── Contexts/
│   ├── Inbox/
│   ├── Processing/
│   ├── Projects/
│   ├── Reference/
│   ├── SomedayMaybe/
│   ├── WeeklyReview/
│   ├── Admin/
│   └── Attachments/
├── Shared/                # Truly shared code
│   ├── BaseEntity.cs
│   ├── Priority.cs
│   ├── Exceptions/
│   └── Persistence/GTDDbContext.cs
├── Infrastructure/        # DI setup, migrations
└── Web/                   # Program.cs, Components, Middleware
```

### Feature Folder Structure

Each feature contains all related files:
- **Entity** (e.g., `ActionItem.cs`)
- **Enums** (e.g., `ActionItemStatus.cs`, `EnergyLevel.cs`)
- **DTOs** (e.g., `ActionItemDto.cs`, `ActionFilterDto.cs`)
- **Interface** (e.g., `IActionService.cs`)
- **Service** (e.g., `ActionService.cs`)
- **Configuration** (e.g., `ActionItemConfiguration.cs`)
- **UI/** subfolder for Razor pages (e.g., `UI/NextActionsPage.razor`)

### Namespace Conventions

- `GTDApp.Features.{FeatureName}` - All feature code
- `GTDApp.Features.{FeatureName}.UI` - Razor components (auto-discovered)
- `GTDApp.Shared` - Shared types (Priority, BaseEntity)
- `GTDApp.Shared.Exceptions` - Exception types
- `GTDApp.Shared.Persistence` - GTDDbContext
- `GTDApp.Infrastructure` - DI registration
- `GTDApp.Web` - Web entry point

### Critical Pattern: IDbContextFactory

**All services must use `IDbContextFactory<GTDDbContext>`**, not direct DbContext injection.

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

This is required for Blazor Server because SignalR connections persist across multiple requests.

### Service Pattern

- Interface and implementation in same feature folder
- Services registered as scoped in `Infrastructure/DependencyInjection.cs`
- **No repository pattern** - DbContext already implements Repository + Unit of Work
- Features can reference other features (e.g., Processing references Actions, Projects, etc.)

### State Management with OnChange Events

Services that need to notify UI components of data changes expose an `OnChange` event. Components subscribe in `OnInitializedAsync` and unsubscribe in `Dispose`.

**Service interface pattern:**
```csharp
public interface IInboxService
{
    event Func<Task>? OnChange;
    Task<List<InboxItemDto>> GetUnprocessedItemsAsync();
    Task<int> GetUnprocessedCountAsync();
    // ... other methods
}
```

**Service implementation:**
```csharp
public class InboxService : IInboxService
{
    public event Func<Task>? OnChange;

    private async Task NotifyChangeAsync()
    {
        if (OnChange != null)
        {
            await OnChange.Invoke();
        }
    }

    public async Task<InboxItemDto> CreateAsync(CreateInboxItemDto dto)
    {
        // ... create logic
        await NotifyChangeAsync();
        return result;
    }
}
```

**Component usage** (implement IDisposable):
```razor
@page "/inbox"
@implements IDisposable
@inject IInboxService InboxService

@code {
    private List<InboxItemDto> _items = new();

    protected override async Task OnInitializedAsync()
    {
        InboxService.OnChange += OnDataChangedAsync;
        await LoadItems();
    }

    private async Task OnDataChangedAsync()
    {
        await LoadItems();
        await InvokeAsync(StateHasChanged);
    }

    private async Task LoadItems()
    {
        _items = await InboxService.GetUnprocessedItemsAsync();
    }

    public void Dispose()
    {
        InboxService.OnChange -= OnDataChangedAsync;
    }
}
```

**Important notes:**
- Always unsubscribe in `Dispose()` to prevent memory leaks
- Use `await InvokeAsync(StateHasChanged)` when updating from event handlers
- Load data with `await` in `OnInitializedAsync` for immediate rendering (no loading flash)
- Cross-component updates happen automatically when services fire `OnChange`

## Testing Requirements

**All new service methods MUST have unit tests.**

### Test Structure

Tests mirror the feature structure:
```
tests/GTDApp.Tests/Features/
├── Actions/ActionServiceTests.cs
├── Contexts/ContextServiceTests.cs
├── Inbox/InboxServiceTests.cs
├── Processing/ProcessingServiceTests.cs
├── Projects/ProjectServiceTests.cs
├── SomedayMaybe/SomedayMaybeServiceTests.cs
└── WeeklyReview/WeeklyReviewServiceTests.cs
```

### Test Setup Pattern

```csharp
public class MyServiceTests : IDisposable
{
    private readonly string _databaseName;
    private readonly GTDDbContext _context;
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly MyService _service;

    public MyServiceTests()
    {
        _databaseName = Guid.NewGuid().ToString();
        _context = TestDbContextFactory.CreateInMemoryContext(_databaseName);
        _contextFactory = TestDbContextFactory.CreateFactory(_context, _databaseName);
        _service = new MyService(_contextFactory, Mock.Of<ILogger<MyService>>());
    }

    public void Dispose() => _context.Dispose();
}
```

### Write Operation Assertions

When testing write operations, use a **fresh context** to verify database state:

```csharp
// Assert - Use fresh context to verify database state
using var assertContext = _contextFactory.CreateDbContext();
var result = await assertContext.Entities.FindAsync(id);
result.Should().BeNull();
```

This matches production behavior where each request gets a new context.

### Test Helpers

- `TestDataBuilder`: Creates test entities with default values
- `TestDbContextFactory.CreateInMemoryContext()`: Creates in-memory context
- `TestDbContextFactory.CreateFactory()`: Creates factory for service injection

### GTD Processing Flow

```
InboxItem → Process → ActionItem | Project | SomedayMaybeItem | ReferenceItem | Delete
```

### bUnit Component Testing

Component tests live in `tests/GTDApp.Tests/Components/` and extend `ComponentTestBase`.

**Known Limitation: Generic Components + EventCallback**

When testing generic Blazor components (e.g., `IrInlineSelect<T>`), combining `EventCallback<T>` parameters with `AddChildContent` in the same builder chain causes C# method resolution conflicts:

```csharp
// ❌ FAILS - compiler confuses bUnit's Add() with other extension methods
var cut = Render<IrInlineSelect<Priority>>(p => p
    .Add(x => x.Value, Priority.Normal)
    .Add(x => x.ValueChanged, callback)  // CS1929 error
    .AddChildContent("<option>...</option>"));

// ✅ WORKS - non-generic components with EventCallback
var cut = Render<IrInlineText>(p => p
    .Add(x => x.Value, "test")
    .Add(x => x.ValueChanged, callback));

// ✅ WORKS - generic components without EventCallback
var cut = Render<IrInlineSelect<Priority>>(p => p
    .Add(x => x.Value, Priority.Normal)
    .AddChildContent("<option>...</option>"));
```

This is not a documented bUnit issue - it's a C# type inference edge case. Workarounds:
- Test callback behavior at the page/integration level instead
- Focus component tests on rendering and styling for generic components with ChildContent

## Technology Stack

.NET 10, Blazor Server, EF Core 10, SQLite, Serilog, xUnit, Moq, FluentAssertions

## Error Handling

- `EntityNotFoundException` for not-found scenarios (throws from services)
- `ErrorBoundary` components for Blazor UI errors
- Global exception handling middleware for HTTP requests

## Logging

Use Serilog structured logging with contextual information:
```csharp
_logger.LogInformation("Operation started with ID: {Id}", id);
_logger.LogError(ex, "Error occurred: {Message}", ex.Message);
```

## What NOT to Do

- **Don't inject DbContext directly** - Use IDbContextFactory
- **Don't implement repository pattern** - DbContext already provides it
- **Don't use fire-and-forget async** - Always await
- **Don't create long-lived DbContext instances** - One per operation
- **Don't put truly shared code in features** - Only Priority and BaseEntity go in Shared
