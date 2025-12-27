# Fluxor Adoption Plan

This document outlines the plan for adopting Fluxor for state management in the GTD app.

## Why Fluxor?

**The Problem**: Components that care about the same state (e.g., inbox count in NavMenu, InboxPage, Home page) must each manually subscribe to `OnChange` events. It's easy to miss a subscription, leading to stale UI.

**The Solution**: Fluxor implements the Redux/Flux pattern - a centralized store where components declare what state they depend on, and the framework handles re-rendering automatically.

**Learning Value**: Redux patterns are industry-standard (React/Redux, Vue/Vuex, Angular/NgRx). Learning Fluxor teaches transferable concepts.

## Core Concepts

```
User Action → Dispatch(Action) → Reducer updates State → Subscribed components auto-render
```

| Concept | Description |
|---------|-------------|
| **State** | Immutable record representing a slice of app state (e.g., `InboxState`) |
| **Action** | Simple record signaling intent (e.g., `InboxItemCreatedAction`) |
| **Reducer** | Pure function: `(State, Action) → NewState` |
| **Effect** | Handles side effects (DB calls, API requests) and dispatches follow-up actions |
| **Store** | The centralized container holding all state; components subscribe to it |

## Package Installation

```bash
dotnet add src/GTDApp package Fluxor.Blazor.Web
dotnet add src/GTDApp package Fluxor.Blazor.Web.ReduxDevTools  # Optional: browser debugging
```

## Implementation Phases

### Phase 1: Infrastructure Setup

**1.1 Register Fluxor in Program.cs**

```csharp
// In Program.cs, after AddRazorComponents()
builder.Services.AddFluxor(options =>
{
    options.ScanAssemblies(typeof(Program).Assembly);
#if DEBUG
    options.UseReduxDevTools();  // Enable browser DevTools in debug
#endif
});
```

**1.2 Add StoreInitializer to App.razor**

```razor
<Fluxor.Blazor.Web.StoreInitializer/>
<Routes />
```

**1.3 Add Fluxor imports to root _Imports.razor**

```razor
@using Fluxor
@using Fluxor.Blazor.Web.Components
```

### Phase 2: Migrate Inbox Feature (Pilot)

The Inbox feature is ideal for piloting because:
- It's the source of the original pain point (badge not updating)
- It's relatively self-contained
- Multiple components depend on its state (NavMenu, InboxPage, Home)

**2.1 Create InboxState**

Location: `src/GTDApp/Features/Inbox/Store/InboxState.cs`

```csharp
using Fluxor;

namespace GTDApp.Features.Inbox.Store;

[FeatureState]
public record InboxState
{
    public List<InboxItemDto> Items { get; init; } = new();
    public int UnprocessedCount { get; init; }
    public bool IsLoading { get; init; }
    public string? Error { get; init; }

    // Required parameterless constructor for Fluxor
    public InboxState() { }
}
```

**2.2 Create Actions**

Location: `src/GTDApp/Features/Inbox/Store/InboxActions.cs`

```csharp
namespace GTDApp.Features.Inbox.Store;

// Load actions
public record LoadInboxAction;
public record LoadInboxSuccessAction(List<InboxItemDto> Items, int Count);
public record LoadInboxFailureAction(string Error);

// Create actions
public record CreateInboxItemAction(string Title, string? Description = null);
public record CreateInboxItemSuccessAction(InboxItemDto Item);
public record CreateInboxItemFailureAction(string Error);

// Delete actions
public record DeleteInboxItemAction(int Id);
public record DeleteInboxItemSuccessAction(int Id);
public record DeleteInboxItemFailureAction(int Id, string Error);
```

**2.3 Create Reducers**

Location: `src/GTDApp/Features/Inbox/Store/InboxReducers.cs`

```csharp
using Fluxor;

namespace GTDApp.Features.Inbox.Store;

public static class InboxReducers
{
    [ReducerMethod]
    public static InboxState ReduceLoadInbox(InboxState state, LoadInboxAction action) =>
        state with { IsLoading = true, Error = null };

    [ReducerMethod]
    public static InboxState ReduceLoadInboxSuccess(InboxState state, LoadInboxSuccessAction action) =>
        state with
        {
            Items = action.Items,
            UnprocessedCount = action.Count,
            IsLoading = false
        };

    [ReducerMethod]
    public static InboxState ReduceLoadInboxFailure(InboxState state, LoadInboxFailureAction action) =>
        state with { IsLoading = false, Error = action.Error };

    [ReducerMethod]
    public static InboxState ReduceCreateInboxItemSuccess(InboxState state, CreateInboxItemSuccessAction action) =>
        state with
        {
            Items = state.Items.Prepend(action.Item).ToList(),
            UnprocessedCount = state.UnprocessedCount + 1
        };

    [ReducerMethod]
    public static InboxState ReduceDeleteInboxItemSuccess(InboxState state, DeleteInboxItemSuccessAction action) =>
        state with
        {
            Items = state.Items.Where(i => i.Id != action.Id).ToList(),
            UnprocessedCount = state.UnprocessedCount - 1
        };
}
```

**2.4 Create Effects**

Location: `src/GTDApp/Features/Inbox/Store/InboxEffects.cs`

Effects handle the actual database operations by calling the existing `IInboxService`:

```csharp
using Fluxor;
using Microsoft.Extensions.Logging;

namespace GTDApp.Features.Inbox.Store;

public class InboxEffects
{
    private readonly IInboxService _inboxService;
    private readonly ILogger<InboxEffects> _logger;

    public InboxEffects(IInboxService inboxService, ILogger<InboxEffects> logger)
    {
        _inboxService = inboxService;
        _logger = logger;
    }

    [EffectMethod]
    public async Task HandleLoadInbox(LoadInboxAction action, IDispatcher dispatcher)
    {
        try
        {
            var items = await _inboxService.GetUnprocessedItemsAsync();
            var count = await _inboxService.GetUnprocessedCountAsync();
            dispatcher.Dispatch(new LoadInboxSuccessAction(items, count));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load inbox items");
            dispatcher.Dispatch(new LoadInboxFailureAction(ex.Message));
        }
    }

    [EffectMethod]
    public async Task HandleCreateInboxItem(CreateInboxItemAction action, IDispatcher dispatcher)
    {
        try
        {
            var item = await _inboxService.CreateAsync(action.Title, action.Description);
            dispatcher.Dispatch(new CreateInboxItemSuccessAction(item));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create inbox item");
            dispatcher.Dispatch(new CreateInboxItemFailureAction(ex.Message));
        }
    }

    [EffectMethod]
    public async Task HandleDeleteInboxItem(DeleteInboxItemAction action, IDispatcher dispatcher)
    {
        try
        {
            await _inboxService.DeleteAsync(action.Id);
            dispatcher.Dispatch(new DeleteInboxItemSuccessAction(action.Id));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete inbox item {Id}", action.Id);
            dispatcher.Dispatch(new DeleteInboxItemFailureAction(action.Id, ex.Message));
        }
    }
}
```

**2.5 Migrate InboxPage.razor**

Before (current):
```razor
@implements IDisposable
@inject IInboxService InboxService

@code {
    private List<InboxItemDto> _items = new();

    protected override async Task OnInitializedAsync()
    {
        InboxService.OnChange += OnInboxChangedAsync;
        await LoadItems();
    }

    // ... manual subscription handling

    public void Dispose()
    {
        InboxService.OnChange -= OnInboxChangedAsync;
    }
}
```

After (with Fluxor):
```razor
@inherits FluxorComponent
@inject IState<InboxState> InboxState
@inject IDispatcher Dispatcher

@* Use InboxState.Value.Items, InboxState.Value.UnprocessedCount directly *@

@code {
    protected override void OnInitialized()
    {
        base.OnInitialized();  // Required for FluxorComponent
        Dispatcher.Dispatch(new LoadInboxAction());
    }

    private void CaptureItem()
    {
        Dispatcher.Dispatch(new CreateInboxItemAction(_newItemTitle.Trim()));
        _newItemTitle = string.Empty;
    }

    private void DeleteItem(int id)
    {
        Dispatcher.Dispatch(new DeleteInboxItemAction(id));
    }

    // No Dispose needed - FluxorComponent handles subscription cleanup
}
```

**2.6 Migrate NavMenu.razor**

```razor
@inherits FluxorComponent
@inject IState<InboxState> InboxState
@inject IDispatcher Dispatcher

@* Badge now automatically updates when any component dispatches inbox actions *@
<span class="badge bg-danger ms-2">@InboxState.Value.UnprocessedCount</span>

@code {
    protected override void OnInitialized()
    {
        base.OnInitialized();
        // Only load if not already loaded
        if (InboxState.Value.Items.Count == 0)
        {
            Dispatcher.Dispatch(new LoadInboxAction());
        }
    }
}
```

### Phase 3: Remove OnChange Pattern from InboxService

Once Fluxor is handling state, remove the `OnChange` event from `IInboxService`:

```csharp
public interface IInboxService
{
    // Remove: event Func<Task>? OnChange;

    Task<List<InboxItemDto>> GetUnprocessedItemsAsync();
    Task<InboxItemDto?> GetNextUnprocessedItemAsync();
    Task<InboxItemDto?> GetByIdAsync(int id);
    Task<InboxItemDto> CreateAsync(string title, string? description = null);
    Task<InboxItemDto> CreateAsync(CreateInboxItemDto dto);
    Task DeleteAsync(int id);
    Task<int> GetUnprocessedCountAsync();
}
```

The service becomes a pure data access layer. State notification is now Fluxor's job.

### Phase 4: Migrate Other Features

Apply the same pattern to other features that have cross-component state dependencies:

| Feature | Key State | Cross-component dependencies |
|---------|-----------|------------------------------|
| Actions | Task list, completion counts | Next Actions, All Tasks, Project details |
| Projects | Project list, counts | Project list, Action assignment |
| Processing | Current item being processed | Processing flow, Inbox count |
| Contexts | Context list | Action filtering, Context management |

## File Structure After Migration

```
src/GTDApp/Features/Inbox/
├── InboxItem.cs
├── InboxItemDto.cs
├── CreateInboxItemDto.cs
├── IInboxService.cs
├── InboxService.cs
├── InboxItemConfiguration.cs
├── Store/                        # NEW: Fluxor state management
│   ├── InboxState.cs
│   ├── InboxActions.cs
│   ├── InboxReducers.cs
│   └── InboxEffects.cs
└── UI/
    ├── InboxPage.razor
    └── InboxDropZone.razor
```

## Testing Strategy

**Unit Testing Reducers** (pure functions, easy to test):
```csharp
[Fact]
public void ReduceCreateInboxItemSuccess_AddsItemAndIncrementsCount()
{
    var state = new InboxState { Items = new(), UnprocessedCount = 0 };
    var item = new InboxItemDto { Id = 1, Title = "Test" };

    var newState = InboxReducers.ReduceCreateInboxItemSuccess(
        state, new CreateInboxItemSuccessAction(item));

    newState.Items.Should().ContainSingle();
    newState.UnprocessedCount.Should().Be(1);
}
```

**Integration Testing Effects**: Effects use the existing services, which are already tested. Effect tests verify the dispatch sequence.

## Important Clarifications

### 1. Initial Load Pattern Fix

The NavMenu example in Phase 2 uses a flawed check:
```csharp
// BAD: What if there are legitimately 0 items?
if (InboxState.Value.Items.Count == 0)
{
    Dispatcher.Dispatch(new LoadInboxAction());
}
```

Instead, add a `HasLoaded` flag to state:
```csharp
public record InboxState
{
    public List<InboxItemDto> Items { get; init; } = new();
    public int UnprocessedCount { get; init; }
    public bool IsLoading { get; init; }
    public bool HasLoaded { get; init; }  // Add this
    public string? Error { get; init; }
}

// In component:
if (!InboxState.Value.HasLoaded && !InboxState.Value.IsLoading)
{
    Dispatcher.Dispatch(new LoadInboxAction());
}
```

### 2. Processing Feature Requires Special Handling

**Critical**: The `ProcessingService` directly manipulates the DbContext, bypassing service-level `OnChange` events. When an inbox item is processed:
- The inbox item is deleted
- A new action/project/etc. is created
- Neither InboxService nor ActionService OnChange events fire

With Fluxor, Processing must dispatch to multiple stores. Options:

**Option A: Effects handle cascade** (Recommended for pilot)
```csharp
// ProcessingEffects.cs
[EffectMethod]
public async Task HandleConvertToAction(ConvertToActionAction action, IDispatcher dispatcher)
{
    var result = await _processingService.ConvertToActionAsync(action.Dto);
    if (result.Success)
    {
        // Dispatch to both stores
        dispatcher.Dispatch(new InboxItemProcessedAction(action.Dto.InboxItemId));
        dispatcher.Dispatch(new ActionCreatedFromProcessingAction(result.ResultingEntityId));
    }
}
```

**Option B: Single "ProcessingCompleted" action with multi-store reducers**
More complex but keeps action dispatch simple.

### 3. Migration Order Constraint

**Do NOT remove OnChange from InboxService until:**
1. All Inbox components are migrated to Fluxor
2. Processing feature is migrated (or at minimum, its Effects dispatch inbox state changes)
3. Any other consumers of InboxService.OnChange are migrated

### 4. Selectors for Derived State

For complex filtering/sorting, add selectors:
```csharp
// InboxSelectors.cs
public static class InboxSelectors
{
    public static IEnumerable<InboxItemDto> GetRecentItems(InboxState state, int count = 5) =>
        state.Items.OrderByDescending(i => i.CreatedAt).Take(count);
}
```

## Migration Checklist

- [ ] Install Fluxor packages
- [ ] Configure Fluxor in Program.cs
- [ ] Add StoreInitializer to App.razor
- [ ] Add Fluxor imports to _Imports.razor
- [ ] Create Inbox Store (State, Actions, Reducers, Effects)
- [ ] Migrate InboxPage to FluxorComponent
- [ ] Migrate NavMenu to FluxorComponent (inbox badge)
- [ ] Migrate Home page inbox count display
- [ ] **Migrate Processing feature Effects (dispatch to InboxState)**
- [ ] Remove OnChange from IInboxService/InboxService
- [ ] Add reducer unit tests
- [ ] Verify Redux DevTools working in browser
- [ ] Document pattern in CLAUDE.md

## References

- [Fluxor GitHub Repository](https://github.com/mrpmorris/Fluxor)
- [Code Maze: Using Fluxor for State Management](https://code-maze.com/fluxor-for-state-management-in-blazor/)
- [DEV Community: Advanced Blazor State Management with Fluxor](https://dev.to/mr_eking/advanced-blazor-state-management-using-fluxor-part-1-696)
- [Syncfusion: CRUD with Fluxor](https://www.syncfusion.com/blogs/post/crud-blazor-datagrid-fluxor)

## Decision Record

**Decision**: Adopt Fluxor for state management
**Date**: 2025-12-12
**Status**: Planned
**Rationale**: See `docs/ARCHITECTURE_PRINCIPLES.md` - addresses root cause of cross-component state sync issues, provides transferable Redux pattern knowledge, battle-tested library over custom implementation.
