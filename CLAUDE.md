## Product Vision

This GTD app aims to be a **universal inbox** - a frictionless capture point for thoughts, tasks, and information from any source. The guiding principle: if a user thinks "I wish I could add items via X", it should already be possible.

When working on inbox capture, integrations, or connectors, read `docs/INBOX_VISION.md` for detailed guidance.

When evaluating architectural changes, technology adoption, or significant refactors, read `docs/ARCHITECTURE_PRINCIPLES.md` for decision-making guidelines.

## Best Practices

Make use of TODO comments, especially when your work leads you to a realization about the project or code that isn't specifically related to what you're working on. Try to make these notes helpful for both humans and future AI agents, and bring them up to your current user when writing them so that they can decide how to address them and structure commits

### "Owner vs Consumer" Principle for Code Placement

When deciding where code lives, identify the owner (the authority that produces, 
manages, or is the source of truth for something) versus consumers (code that uses 
or reacts to it). 

Code always lives with its owner. Consumers import/reference/subscribe to it — they
don't pull it to their location just because they need it.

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

# Run all tests
dotnet test

# Run a single test file
dotnet test --filter "FullyQualifiedName~InboxServiceTests"

# Run a single test method
dotnet test --filter "FullyQualifiedName~InboxServiceTests.CreateAsync_ValidItem_ReturnsCreatedItem"
```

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
- **Store/** subfolder for Fluxor state (e.g., `Store/InboxState.cs`, `Store/InboxReducers.cs`)
- **UI/** subfolder for Razor pages (e.g., `UI/NextActionsPage.razor`)

### Namespace Conventions

- `GTDApp.Features.{FeatureName}` - All feature code
- `GTDApp.Features.{FeatureName}.Store` - Fluxor state, actions, reducers, effects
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

### State Management with Fluxor

The app uses **Fluxor** (Redux pattern for Blazor) for centralized state management. This replaces manual `OnChange` event subscriptions with a predictable, unidirectional data flow.

**Store structure** (in `Features/{Feature}/Store/`):
```
Store/
├── {Feature}State.cs      # Immutable state record
├── {Feature}Actions.cs    # Action records (events)
├── {Feature}Reducers.cs   # Pure functions for state transitions
└── {Feature}Effects.cs    # Side effects (API calls)
```

**State** (immutable record with `[FeatureState]` attribute):
```csharp
[FeatureState]
public record InboxState
{
    public IReadOnlyList<InboxItemDto> Items { get; init; } = Array.Empty<InboxItemDto>();
    public int UnprocessedCount { get; init; }
    public bool IsLoading { get; init; }
    public bool HasLoaded { get; init; }  // Prevents duplicate fetches
    public string? Error { get; init; }
    public InboxState() { }  // Required for Fluxor
}
```

**Actions** (simple record types):
```csharp
public record LoadInboxAction;
public record LoadInboxSuccessAction(IReadOnlyList<InboxItemDto> Items, int Count);
public record LoadInboxFailureAction(string Error);
```

**Reducers** (pure functions, static class):
```csharp
public static class InboxReducers
{
    [ReducerMethod]
    public static InboxState ReduceLoadInboxSuccess(InboxState state, LoadInboxSuccessAction action) =>
        state with
        {
            Items = action.Items,
            UnprocessedCount = action.Count,
            IsLoading = false,
            HasLoaded = true,
            Error = null
        };
}
```

**Effects** (side effects call services, dispatch results):
```csharp
public class InboxEffects(IInboxService inboxService, ILogger<InboxEffects> logger)
{
    [EffectMethod]
    public async Task HandleLoadInbox(LoadInboxAction action, IDispatcher dispatcher)
    {
        try
        {
            var items = await inboxService.GetUnprocessedItemsAsync();
            var count = await inboxService.GetUnprocessedCountAsync();
            dispatcher.Dispatch(new LoadInboxSuccessAction(items, count));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to load inbox");
            dispatcher.Dispatch(new LoadInboxFailureAction(ex.Message));
        }
    }
}
```

**Component usage** (inherit FluxorComponent for auto-subscription):
```razor
@inherits FluxorComponent
@inject IState<InboxState> InboxState
@inject IDispatcher Dispatcher

<div>Count: @InboxState.Value.UnprocessedCount</div>

@code {
    protected override void OnInitialized()
    {
        base.OnInitialized();  // Required for FluxorComponent
        if (!InboxState.Value.HasLoaded && !InboxState.Value.IsLoading)
        {
            Dispatcher.Dispatch(new LoadInboxAction());
        }
    }
}
```

**Cross-feature updates** (features can listen to other features' actions):
```csharp
// In InboxReducers, handle action from Processing feature
[ReducerMethod]
public static InboxState ReduceInboxItemProcessed(InboxState state, InboxItemProcessedAction action) =>
    state with
    {
        Items = state.Items.Where(i => i.Id != action.InboxItemId).ToList(),
        UnprocessedCount = Math.Max(0, state.UnprocessedCount - 1)
    };
```

**Important notes:**
- State records must have a parameterless constructor for Fluxor
- Use `HasLoaded` flag to prevent re-fetching on navigation
- `FluxorComponent` auto-subscribes to state changes (no manual dispose needed)
- Cross-feature actions enable coordinated state updates across stores

## Testing Requirements

**All new service methods MUST have unit tests.**

### Test Structure

Tests mirror the feature structure:
```
tests/GTDApp.Tests/Features/
├── Actions/ActionServiceTests.cs
├── Contexts/ContextServiceTests.cs
├── Inbox/
│   ├── InboxServiceTests.cs
│   └── Store/InboxReducersTests.cs    # Fluxor reducer tests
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

## Technology Stack

.NET 10, Blazor Server, EF Core 10, SQLite, Fluxor, Serilog, xUnit, Moq, FluentAssertions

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
