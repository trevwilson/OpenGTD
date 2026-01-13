# Global Undo/Redo Implementation Plan

This document outlines the plan for implementing global undo/redo functionality with Ctrl+Z / Ctrl+Y keyboard shortcuts.

## The Challenge

Unlike pure frontend apps where undo just reverts in-memory state, our GTD app persists to SQLite. **Undo must reverse actual database operations**, not just UI state. This requires a different approach than Redux-style state history.

## Architecture Overview

```
User Action → Service executes DB operation → Push UndoableCommand to stack
                                                      ↓
User presses Ctrl+Z → UndoService.Undo() → Execute command's Undo() → Toast notification
```

### Two-Layer Design

| Layer | Responsibility |
|-------|----------------|
| **UndoService** | Generic stack management, keyboard handling, toast integration |
| **UndoableCommand** | Domain-specific: knows how to undo/redo a specific operation |

## Core Components

### 1. IUndoableCommand Interface

```csharp
namespace OpenGTD.Shared.Undo;

public interface IUndoableCommand
{
    /// <summary>
    /// Human-readable description for toast (e.g., "Deleted inbox item: Buy groceries")
    /// </summary>
    string Description { get; }

    /// <summary>
    /// Reverse the operation
    /// </summary>
    Task UndoAsync();

    /// <summary>
    /// Re-apply the operation after undo
    /// </summary>
    Task RedoAsync();
}
```

### 2. UndoService

```csharp
namespace OpenGTD.Shared.Undo;

public interface IUndoService
{
    bool CanUndo { get; }
    bool CanRedo { get; }
    string? LastUndoDescription { get; }
    string? LastRedoDescription { get; }

    void Push(IUndoableCommand command);
    Task UndoAsync();
    Task RedoAsync();
    void Clear();

    event Func<Task>? OnChange;
}

public class UndoService : IUndoService
{
    private readonly Stack<IUndoableCommand> _undoStack = new();
    private readonly Stack<IUndoableCommand> _redoStack = new();
    private readonly IToastService _toastService;
    private readonly ILogger<UndoService> _logger;
    private readonly int _maxStackSize;

    public UndoService(
        IToastService toastService,
        ILogger<UndoService> logger,
        IOptions<UndoOptions>? options = null)
    {
        _toastService = toastService;
        _logger = logger;
        _maxStackSize = options?.Value.MaxStackSize ?? 50;
    }

    public bool CanUndo => _undoStack.Count > 0;
    public bool CanRedo => _redoStack.Count > 0;
    public string? LastUndoDescription => _undoStack.TryPeek(out var cmd) ? cmd.Description : null;
    public string? LastRedoDescription => _redoStack.TryPeek(out var cmd) ? cmd.Description : null;

    public event Func<Task>? OnChange;

    public void Push(IUndoableCommand command)
    {
        _undoStack.Push(command);
        _redoStack.Clear();  // Clear redo stack on new action

        // Trim if over max size
        while (_undoStack.Count > _maxStackSize)
        {
            // Remove oldest (bottom of stack) - need to reverse, remove, reverse back
            var temp = _undoStack.ToList();
            temp.RemoveAt(temp.Count - 1);
            _undoStack.Clear();
            foreach (var item in temp.AsEnumerable().Reverse())
                _undoStack.Push(item);
        }

        OnChange?.Invoke();
        _logger.LogDebug("Pushed undo command: {Description}", command.Description);
    }

    public async Task UndoAsync()
    {
        if (!CanUndo) return;

        var command = _undoStack.Pop();
        try
        {
            await command.UndoAsync();
            _redoStack.Push(command);
            _toastService.ShowInfo($"Undone: {command.Description}");
            _logger.LogInformation("Undone: {Description}", command.Description);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to undo: {Description}", command.Description);
            _toastService.ShowError($"Failed to undo: {command.Description}");
            _undoStack.Push(command);  // Put it back
        }

        await (OnChange?.Invoke() ?? Task.CompletedTask);
    }

    public async Task RedoAsync()
    {
        if (!CanRedo) return;

        var command = _redoStack.Pop();
        try
        {
            await command.RedoAsync();
            _undoStack.Push(command);
            _toastService.ShowInfo($"Redone: {command.Description}");
            _logger.LogInformation("Redone: {Description}", command.Description);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to redo: {Description}", command.Description);
            _toastService.ShowError($"Failed to redo: {command.Description}");
            _redoStack.Push(command);  // Put it back
        }

        await (OnChange?.Invoke() ?? Task.CompletedTask);
    }

    public void Clear()
    {
        _undoStack.Clear();
        _redoStack.Clear();
        OnChange?.Invoke();
    }
}
```

### 3. Keyboard Handler Component

```razor
@* GlobalKeyboardHandler.razor - Add to MainLayout *@
@implements IDisposable
@inject IUndoService UndoService
@inject IJSRuntime JS

@code {
    private DotNetObjectReference<GlobalKeyboardHandler>? _dotNetRef;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _dotNetRef = DotNetObjectReference.Create(this);
            await JS.InvokeVoidAsync("registerGlobalKeyHandler", _dotNetRef);
        }
    }

    [JSInvokable]
    public async Task HandleKeyDown(string key, bool ctrlKey, bool shiftKey)
    {
        if (!ctrlKey) return;

        if (key == "z" && !shiftKey && UndoService.CanUndo)
        {
            await UndoService.UndoAsync();
        }
        else if ((key == "y" || (key == "z" && shiftKey)) && UndoService.CanRedo)
        {
            await UndoService.RedoAsync();
        }
    }

    public void Dispose()
    {
        _dotNetRef?.Dispose();
    }
}
```

**JavaScript (keyboard-handler.js):**
```javascript
window.registerGlobalKeyHandler = (dotNetRef) => {
    document.addEventListener('keydown', async (e) => {
        // Don't intercept when in input/textarea
        if (e.target.tagName === 'INPUT' || e.target.tagName === 'TEXTAREA') {
            // Unless it's specifically Ctrl+Z/Y without text selected
            if (!e.ctrlKey) return;
        }

        if (e.ctrlKey && (e.key === 'z' || e.key === 'y')) {
            e.preventDefault();
            await dotNetRef.invokeMethodAsync('HandleKeyDown', e.key, e.ctrlKey, e.shiftKey);
        }
    });
};
```

## Example: Undoable Commands for Inbox

### Delete Inbox Item Command

```csharp
namespace OpenGTD.Features.Inbox.Undo;

public class DeleteInboxItemCommand : IUndoableCommand
{
    private readonly IInboxService _inboxService;
    private readonly InboxItemDto _deletedItem;
    private int? _restoredId;

    public DeleteInboxItemCommand(IInboxService inboxService, InboxItemDto deletedItem)
    {
        _inboxService = inboxService;
        _deletedItem = deletedItem;
    }

    public string Description => $"Delete inbox item: {Truncate(_deletedItem.Title, 30)}";

    public async Task UndoAsync()
    {
        // Recreate the item
        var restored = await _inboxService.CreateAsync(new CreateInboxItemDto
        {
            Title = _deletedItem.Title,
            Description = _deletedItem.Description,
            // Restore other properties...
        });
        _restoredId = restored.Id;
    }

    public async Task RedoAsync()
    {
        // Delete again using the restored ID
        if (_restoredId.HasValue)
        {
            await _inboxService.DeleteAsync(_restoredId.Value);
        }
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..(maxLength - 3)] + "...";
}
```

### Create Inbox Item Command

```csharp
public class CreateInboxItemCommand : IUndoableCommand
{
    private readonly IInboxService _inboxService;
    private readonly CreateInboxItemDto _createDto;
    private int _createdId;

    public CreateInboxItemCommand(
        IInboxService inboxService,
        CreateInboxItemDto createDto,
        int createdId)
    {
        _inboxService = inboxService;
        _createDto = createDto;
        _createdId = createdId;
    }

    public string Description => $"Create inbox item: {Truncate(_createDto.Title, 30)}";

    public async Task UndoAsync()
    {
        await _inboxService.DeleteAsync(_createdId);
    }

    public async Task RedoAsync()
    {
        var item = await _inboxService.CreateAsync(_createDto);
        _createdId = item.Id;
    }
}
```

### Process Inbox Item Command (Complex)

```csharp
public class ProcessInboxItemCommand : IUndoableCommand
{
    private readonly IProcessingService _processingService;
    private readonly IInboxService _inboxService;
    private readonly InboxItemDto _originalItem;
    private readonly ProcessingDecision _decision;
    private ProcessingResult? _result;

    public string Description => $"Process inbox item: {Truncate(_originalItem.Title, 30)}";

    public async Task UndoAsync()
    {
        // 1. Delete whatever was created (action, project, etc.)
        if (_result != null)
        {
            await _processingService.ReverseProcessingAsync(_result);
        }

        // 2. Restore the inbox item
        await _inboxService.CreateAsync(new CreateInboxItemDto
        {
            Title = _originalItem.Title,
            Description = _originalItem.Description,
            // ... restore all original properties
        });
    }

    public async Task RedoAsync()
    {
        // Find the restored inbox item and process it again
        // ... implementation depends on how we track the restored item
    }
}
```

## Which Operations Should Be Undoable?

### Definitely Undoable (User Data Mutations)

| Operation | Undo Action | Complexity |
|-----------|-------------|------------|
| Create inbox item | Delete it | Low |
| Delete inbox item | Recreate with stored data | Medium |
| Process inbox item | Reverse: delete created entity, restore inbox item | High |
| Complete task | Mark incomplete | Low |
| Delete task | Recreate with stored data | Medium |
| Edit any entity | Restore previous values | Medium |
| Create project | Delete it | Low |
| Delete project | Recreate (what about associated actions?) | High |
| Move to Someday/Maybe | Move back | Medium |

### Not Undoable (View State / Navigation)

- Page navigation
- Filter changes
- Sort order changes
- Expanding/collapsing sections
- Search queries

### Complex Considerations

**Cascading operations**: If deleting a project also affects its actions, the undo command needs to capture and restore all affected entities.

**Timing-sensitive data**: Some fields like `CompletedAt` timestamps should be restored to their original values, not regenerated.

**ID preservation**: When undoing a delete, we create a new record with a new ID. The undo command tracks this for redo.

## Integration with Services

### Option A: Service Methods Return Commands (Recommended)

```csharp
public interface IInboxService
{
    Task<(InboxItemDto Item, IUndoableCommand Command)> CreateWithUndoAsync(CreateInboxItemDto dto);
    Task<IUndoableCommand> DeleteWithUndoAsync(int id);
}
```

Usage in component:
```csharp
var (item, undoCommand) = await InboxService.CreateWithUndoAsync(dto);
UndoService.Push(undoCommand);
```

### Option B: Separate Undo Factory

```csharp
public interface IUndoCommandFactory
{
    IUndoableCommand CreateDeleteInboxCommand(InboxItemDto item);
    IUndoableCommand CreateProcessInboxCommand(InboxItemDto item, ProcessingResult result);
    // ...
}
```

### Option C: Integration with Fluxor Effects

If Fluxor is adopted, Effects can push undo commands:

```csharp
[EffectMethod]
public async Task HandleDeleteInboxItem(DeleteInboxItemAction action, IDispatcher dispatcher)
{
    var item = await _inboxService.GetByIdAsync(action.Id);
    await _inboxService.DeleteAsync(action.Id);

    _undoService.Push(new DeleteInboxItemCommand(_inboxService, item));

    dispatcher.Dispatch(new DeleteInboxItemSuccessAction(action.Id));
}
```

## Toast Integration

### Package: Blazored.Toast

```bash
dotnet add src/OpenGTD package Blazored.Toast
```

### Setup

**Program.cs:**
```csharp
builder.Services.AddBlazoredToast();
```

**_Imports.razor:**
```razor
@using Blazored.Toast
@using Blazored.Toast.Services
```

**MainLayout.razor:**
```razor
<BlazoredToasts Position="ToastPosition.BottomRight"
                Timeout="5"
                ShowProgressBar="true"
                ShowCloseButton="true" />
```

### Toast Messages

| Event | Toast Type | Message |
|-------|------------|---------|
| Undo success | Info | "Undone: Delete inbox item: Buy groceries" |
| Redo success | Info | "Redone: Delete inbox item: Buy groceries" |
| Undo failed | Error | "Failed to undo: Delete inbox item: Buy groceries" |
| Nothing to undo | Warning | "Nothing to undo" (or just no-op silently) |

## UI Indicators (Optional)

### Undo/Redo Buttons in Toolbar

```razor
<div class="undo-toolbar">
    <button @onclick="UndoService.UndoAsync"
            disabled="@(!UndoService.CanUndo)"
            title="@($"Undo: {UndoService.LastUndoDescription}")">
        <i class="bi bi-arrow-counterclockwise"></i>
    </button>
    <button @onclick="UndoService.RedoAsync"
            disabled="@(!UndoService.CanRedo)"
            title="@($"Redo: {UndoService.LastRedoDescription}")">
        <i class="bi bi-arrow-clockwise"></i>
    </button>
</div>
```

### Keyboard Shortcut Hints

Show "Ctrl+Z to undo" in toasts or as hints when actions are performed.

## Implementation Phases

### Phase 1: Foundation
- [ ] Create `IUndoableCommand` interface
- [ ] Create `IUndoService` and `UndoService`
- [ ] Add Blazored.Toast package and configure
- [ ] Register services in DI
- [ ] Create keyboard handler JS + Blazor component
- [ ] Add to MainLayout

### Phase 2: Inbox Operations
- [ ] `DeleteInboxItemCommand`
- [ ] `CreateInboxItemCommand`
- [ ] Update InboxService or components to push commands
- [ ] Test undo/redo flow

### Phase 3: Task/Action Operations
- [ ] `CompleteTaskCommand`
- [ ] `DeleteTaskCommand`
- [ ] `EditTaskCommand` (captures before/after state)

### Phase 4: Processing Operations
- [ ] `ProcessInboxItemCommand` (complex - reverses processing)
- [ ] Add `ReverseProcessingAsync` to ProcessingService

### Phase 5: Project Operations
- [ ] `CreateProjectCommand`
- [ ] `DeleteProjectCommand` (handle cascading?)
- [ ] `EditProjectCommand`

### Phase 6: Polish
- [ ] Undo/Redo toolbar buttons
- [ ] Keyboard shortcut hints
- [ ] Handle edge cases (undo when entity was modified elsewhere)
- [ ] Consider undo history persistence across page refreshes (optional)

## File Structure

```
src/OpenGTD/
├── Shared/
│   └── Undo/
│       ├── IUndoableCommand.cs
│       ├── IUndoService.cs
│       ├── UndoService.cs
│       └── UndoOptions.cs
├── Features/
│   ├── Inbox/
│   │   └── Undo/
│   │       ├── CreateInboxItemCommand.cs
│   │       └── DeleteInboxItemCommand.cs
│   ├── Actions/
│   │   └── Undo/
│   │       ├── CompleteTaskCommand.cs
│   │       └── DeleteTaskCommand.cs
│   └── Processing/
│       └── Undo/
│           └── ProcessInboxItemCommand.cs
├── Web/
│   └── Components/
│       └── Layout/
│           └── GlobalKeyboardHandler.razor
└── wwwroot/
    └── js/
        └── keyboard-handler.js
```

## Open Questions

1. **Undo across page navigation?** Should undo history persist when navigating? Currently yes (service is scoped to circuit).

2. **Undo history limit?** Suggested: 50 operations. Configurable via `UndoOptions`.

3. **Undo persistence?** Should undo history survive page refresh? Probably not for V1 - adds significant complexity (would need to serialize commands or use event sourcing).

4. **Conflict handling?** What if someone undoes deleting an item that was already re-created elsewhere? Need graceful error handling.

5. **Compound operations?** Should "Process inbox → Create project with 3 actions" be one undo or multiple? Probably one (single user intent).

6. **Integration with Fluxor?** Designed to work alongside Fluxor but not dependent on it. Can be implemented before or after Fluxor adoption.

## References

- [Redux: Implementing Undo History](https://redux.js.org/usage/implementing-undo-history)
- [Command Pattern with Undo/Redo in C#](https://dev.to/alikolahdoozan/command-pattern-with-undo-and-redo-in-cnet-c0n)
- [Blazored.Toast](https://github.com/Blazored/Toast)
- [CodeProject: Multilevel Undo and Redo](https://www.codeproject.com/articles/Multilevel-Undo-and-Redo-Implementation-in-Cshar-2)

## Decision Record

**Decision**: Command pattern for undo/redo with database persistence
**Date**: 2025-12-12
**Status**: Planned
**Rationale**:
- Redux-style state history only works for in-memory state; we need DB-level reversal
- Command pattern lets each operation define its own undo logic
- Decoupled from Fluxor - can implement before or after
- Toast feedback addresses the "what was undone?" visibility issue
