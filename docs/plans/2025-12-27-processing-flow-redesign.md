# Processing Flow Redesign: Smart Capture & Keyboard-First Processing

**Created**: 2025-12-27
**Status**: Planning
**Epic**: OpenGTD-??? (TBD after plan approval)

## Executive Summary

Redesign the GTD processing flow to support:
1. **Smart capture** with inline metadata extraction (`@context`, `+project`, `5min`, etc.)
2. **Keyboard-first processing** with single-keystroke destinations
3. **Pre-filled suggestions** during processing based on captured metadata
4. **Autocomplete** during capture for contexts, projects, and other entities

The goal: power users can capture with embedded metadata and confirm processing decisions with a single `Enter` keystroke, while maintaining GTD decision-tree integrity through UI layout that embeds the tree structure visually.

---

## Current State Analysis

### InboxItem Entity (Current)
```csharp
public class InboxItem : BaseEntity
{
    public string Title { get; set; }
    public string? Description { get; set; }
    public InboxItemType Type { get; set; }  // Note, FileReference, Link, Email
    public DateTime CapturedAt { get; set; }
    public string? SourcePath { get; set; }
    public string? ExternalId { get; set; }
    public string? ExternalSource { get; set; }
    public ICollection<Attachment> Attachments { get; set; }
}
```

### Current Capture Flow
- Simple text input with Enter to submit
- No parsing or metadata extraction
- Drag-and-drop support for files/URLs with type detection

### Current Processing Flow
- Wizard-style with explicit GTD decision steps:
  1. IsActionable? → Yes/No
  2. NotActionableOptions → Reference/SomedayMaybe/Delete
  3. TwoMinuteRule → DoNow/TakesLonger
  4. SingleOrProject → Action/Project
  5. Details form for chosen destination
- Uses Fluxor for state management
- Validates via FluentValidation before conversion

### Pain Points
- Each item requires clicking through decision tree even when answer is obvious
- No way to embed metadata at capture time
- No keyboard shortcuts for rapid processing
- Processing speed limited by UI navigation, not user cognition

---

## Design Decisions

### 1. Skip Beginner Wizard Mode
We're building a GTD **tool**, not a GTD **course**. Users can learn GTD elsewhere; our job is to be fast for people who know what they're doing.

### 2. Single Processing Mode with Pre-filled Suggestions
All users see the same UI. Smart extraction pre-fills fields; users confirm or override.

### 3. Strip Exact Matches Only
When `@phone` is typed and matches a known context, strip it from text and store as suggestion. Never strip heuristic guesses (e.g., don't strip "call" just because it suggests @phone).

### 4. Inline Project Creation with Confirmation
`+new:project-name` syntax creates project during processing confirmation, not immediately at capture.

### 5. No Bulk Operations
Personal GTD doesn't need batch processing. Fast single-item processing makes batch unnecessary.

### 6. Decision Tree via Layout, Not Steps
The UI layout itself encodes the GTD decision tree. Actionable options grouped together, non-actionable options grouped separately. No explicit "Is this actionable?" step.

---

## Data Model Changes

### InboxItem Entity (Proposed)
```csharp
public class InboxItem : BaseEntity
{
    // Existing fields
    public string Title { get; set; }              // Cleaned text (metadata stripped)
    public string? Description { get; set; }
    public InboxItemType Type { get; set; }
    public DateTime CapturedAt { get; set; }
    public string? SourcePath { get; set; }
    public string? ExternalId { get; set; }
    public string? ExternalSource { get; set; }
    public ICollection<Attachment> Attachments { get; set; }

    // NEW: Original input for debugging/audit
    public string? RawTitle { get; set; }

    // NEW: Extracted suggestions (nullable = not extracted)
    public int? SuggestedContextId { get; set; }
    public int? SuggestedProjectId { get; set; }
    public string? PendingProjectName { get; set; }     // For +new:xyz syntax
    public Priority? SuggestedPriority { get; set; }
    public int? SuggestedTimeMinutes { get; set; }
    public DateOnly? SuggestedDueDate { get; set; }
    public ProcessingDestination? SuggestedDestination { get; set; }

    // Navigation properties for suggestions
    public Context? SuggestedContext { get; set; }
    public Project? SuggestedProject { get; set; }
}

public enum ProcessingDestination
{
    Action,
    Project,
    Delegate,
    Reference,
    SomedayMaybe,
    Trash
}
```

### Migration Considerations
- All new fields are nullable; existing items continue to work
- `RawTitle` can be null for items created before this feature
- No breaking changes to existing data

---

## Inline Syntax Specification

### Token Patterns
| Pattern | Meaning | Example | Extraction |
|---------|---------|---------|------------|
| `@word` | Context | `@phone` | SuggestedContextId (if matches) |
| `+word` or `#word` | Project | `+finance` | SuggestedProjectId (if matches) |
| `+new:word` | Create project | `+new:vacation` | PendingProjectName |
| `~someday` or `~later` | Destination | `~someday` | SuggestedDestination = SomedayMaybe |
| `~trash` or `~delete` | Destination | `~trash` | SuggestedDestination = Trash |
| `~ref` | Destination | `~ref` | SuggestedDestination = Reference |
| `!high` or `!1` | Priority | `!high` | SuggestedPriority = High |
| `!low` or `!3` | Priority | `!low` | SuggestedPriority = Low |
| `Nmin` or `Nm` | Time estimate | `5min`, `30m` | SuggestedTimeMinutes |
| `Nh` or `Nhr` | Time estimate | `2h`, `1hr` | SuggestedTimeMinutes (× 60) |
| `due:date` | Due date | `due:friday`, `due:2025-01-15` | SuggestedDueDate |

### Parsing Rules
1. Tokens are whitespace-separated or at string boundaries
2. Case-insensitive matching for context/project names
3. Exact match required for context/project (no fuzzy matching)
4. If `@word` doesn't match any context, leave in text (don't strip)
5. Multiple tokens of same type: last one wins (or first? TBD)
6. Tokens can appear anywhere in the string

### Examples
| Input | Cleaned Title | Extracted |
|-------|---------------|-----------|
| `Call dentist @phone 5min` | `Call dentist` | context: @phone, time: 5 |
| `Review Q3 +finance !high` | `Review Q3` | project: finance, priority: High |
| `Learn Spanish ~someday` | `Learn Spanish` | destination: SomedayMaybe |
| `Buy milk @errands @home` | `Buy milk` | context: @home (last wins) |
| `Call dentist @unknown` | `Call dentist @unknown` | (nothing - no match) |
| `Vacation planning +new:summer-2025` | `Vacation planning` | pendingProject: summer-2025 |

---

## Parser Implementation

### Location Decision
The parser needs to run:
1. **Server-side** (InboxService) - for API-based captures, integrations
2. **Client-side** (Blazor) - for live preview during typing

**Recommendation**: Implement in C# as a shared service. Blazor Server runs C# on server anyway, so same code works. For future Blazor WASM or mobile, it would still work.

### Interface
```csharp
public interface IInboxParserService
{
    ParseResult Parse(string rawInput, IEnumerable<ContextDto> contexts, IEnumerable<ProjectDto> projects);
}

public record ParseResult(
    string CleanedTitle,
    int? ContextId,
    int? ProjectId,
    string? PendingProjectName,
    Priority? Priority,
    int? TimeMinutes,
    DateOnly? DueDate,
    ProcessingDestination? Destination
);
```

### Implementation Notes
- Use regex for token detection
- Pre-build lookup dictionaries for context/project name matching
- Handle edge cases: tokens in quotes? (probably don't parse), URLs containing @ signs (skip URLs)

---

## Autocomplete Component

### Trigger Behavior
| Trigger | Shows | Filter |
|---------|-------|--------|
| `@` | Active contexts | By name prefix |
| `+` or `#` | Active projects + "Create new..." | By title prefix |
| `~` | Destinations (someday, ref, trash) | By name prefix |
| `!` | Priority levels | By name prefix |

### Component Design
Create `InboxAutocompleteInput.razor`:
- Wraps existing `IrInput`
- Tracks cursor position to detect trigger characters
- Shows dropdown positioned near cursor
- Keyboard navigation: Up/Down/Tab/Enter/Escape
- Displays shortcut hints (e.g., `@phone (p)` for Tab-complete)

### Data Loading
- Contexts and projects loaded once on component mount
- Cached in component state (or use Fluxor if we add context/project stores)
- Refresh on focus if stale (> 5 min old?)

### Accessibility
- ARIA attributes for dropdown
- Screen reader announcements for selection
- Focus management

---

## Processing UI Redesign

### Layout
```
┌─────────────────────────────────────────────────────┐
│  "Call dentist"                                1/23 │
├─────────────────────────────────────────────────────┤
│               ACTIONABLE                            │
│    [A] Action ✓    [P] Project     [D] Delegate    │
├─────────────────────────────────────────────────────┤
│             NOT ACTIONABLE                          │
│    [R] Reference   [S] Someday     [X] Trash       │
├─────────────────────────────────────────────────────┤
│  @phone ✓          +health         ~5min ✓         │
│  [C] context       [O] project     [T] time        │
├─────────────────────────────────────────────────────┤
│  [Enter] Confirm                    [?] Help       │
└─────────────────────────────────────────────────────┘
```

### Key Features
1. **Single screen** - no wizard steps
2. **Pre-selected destination** based on suggestions (✓ indicator)
3. **Pre-filled metadata** from extraction (✓ indicator)
4. **Keyboard shortcuts** visible on every action
5. **Grouped by GTD decision** - actionable vs non-actionable
6. **Progress indicator** - item count

### Keystroke Grammar
| Key | Action |
|-----|--------|
| `Enter` | Confirm current selections, process item |
| `A` | Select Action destination |
| `P` | Select Project destination (create new project) |
| `D` | Select Delegate destination |
| `R` | Select Reference destination |
| `S` | Select SomedayMaybe destination |
| `X` | Select Trash (delete) |
| `C` | Focus/cycle context picker |
| `O` | Focus/cycle project picker (O = "owns") |
| `T` | Focus time estimate input |
| `!` | Cycle priority |
| `E` | Edit item title |
| `Tab` | Move to next editable field |
| `Shift+Tab` | Move to previous editable field |
| `?` | Show help / GTD decision tree reference |
| `Ctrl+Z` | Undo last processed item |
| `Escape` | Cancel / close pickers |

### Optimistic Updates
1. User presses `Enter`
2. Item immediately animates out (fly to destination)
3. Next item appears
4. Server sync happens in background
5. If sync fails, item returns with error message
6. Undo available for ~10 seconds

### Undo Implementation
- Maintain stack of last N processed items
- `Ctrl+Z` pops most recent, restores to inbox
- Toast notification with undo button as alternative
- Stack clears on navigation away from processing

---

## Keyboard Handling Architecture

### Challenge
Blazor's keyboard handling is element-focused. We need page-level shortcuts.

### Approach
1. **JS Interop** for global keydown listener
2. **Focus tracking** - don't capture when input focused (unless it's our processing shortcuts)
3. **Modal state** - disable global shortcuts when picker/modal open

### Implementation
```csharp
// ProcessingPage.razor
@inject IJSRuntime JS

protected override async Task OnAfterRenderAsync(bool firstRender)
{
    if (firstRender)
    {
        _keyboardRef = DotNetObjectReference.Create(this);
        await JS.InvokeVoidAsync("GTD.keyboard.register", _keyboardRef);
    }
}

[JSInvokable]
public async Task HandleKeyPress(string key, bool ctrl, bool shift, bool alt)
{
    if (_pickerOpen) return;  // Ignore when picker has focus

    switch (key)
    {
        case "Enter": await ConfirmProcessing(); break;
        case "a": SelectDestination(ProcessingDestination.Action); break;
        // ... etc
    }
}
```

```javascript
// keyboard.js
window.GTD = window.GTD || {};
window.GTD.keyboard = {
    register: function(dotNetRef) {
        document.addEventListener('keydown', (e) => {
            if (e.target.tagName === 'INPUT' || e.target.tagName === 'TEXTAREA') {
                if (e.key !== 'Escape') return;  // Only Escape escapes inputs
            }
            dotNetRef.invokeMethodAsync('HandleKeyPress', e.key, e.ctrlKey, e.shiftKey, e.altKey);
        });
    }
};
```

---

## Animation & Visual Feedback

### Item Transitions
- **Enter**: Fade in + slide from left
- **Exit (processed)**: Fly to destination edge (right for actions/projects, down for reference, up for trash?)
- **Exit (undo)**: Reverse animation, item returns

### Selection Feedback
- **Destination buttons**: Highlight on hover/focus, solid fill when selected
- **Metadata fields**: Checkmark or highlight when pre-filled
- **Keyboard hint**: Subtle pulse when corresponding key pressed

### CSS Approach
Use CSS transitions/animations, triggered by class changes. Avoid JS animation libraries for simplicity.

```css
.inbox-item-enter { animation: slideIn 200ms ease-out; }
.inbox-item-exit-action { animation: flyRight 250ms ease-in forwards; }
.inbox-item-exit-trash { animation: flyUp 200ms ease-in forwards; }
```

---

## Testing Strategy

### Unit Tests
1. **Parser tests** - all token types, edge cases, no-match scenarios
2. **Reducer tests** - state changes for processing actions
3. **Service tests** - processing with suggestions applied

### Integration Tests
1. Capture with inline syntax → verify extraction
2. Process item → verify entity creation with correct metadata
3. Undo → verify item restored

### E2E Tests (future)
1. Full capture-to-process flow with keyboard only
2. Autocomplete interaction
3. Undo/redo behavior

---

## Implementation Phases

### Phase 1: Data Model & Parser
- Add suggestion fields to InboxItem
- Implement IInboxParserService
- Update InboxService to use parser
- Database migration
- Unit tests for parser

### Phase 2: Capture UI with Autocomplete
- Create InboxAutocompleteInput component
- Add live preview of extracted metadata
- Integrate with InboxPage
- Load contexts/projects for autocomplete

### Phase 3: Processing UI Redesign
- New single-screen processing layout
- Keyboard shortcut infrastructure
- Pre-fill from suggestions
- Remove wizard steps

### Phase 4: Optimistic Updates & Undo
- Animation system
- Undo stack
- Error recovery

### Phase 5: Polish
- Accessibility audit
- Performance optimization (preload next items)
- Help overlay / keyboard shortcut reference
- Edge case handling

---

## Open Questions

### 1. Token Collision
What if user types `@phone` but means it literally (not as context)?
- **Option A**: Always parse, user edits if wrong
- **Option B**: Escape syntax (`\@phone` or `"@phone"`)
- **Recommendation**: Option A for now; false positives rare in practice

### 2. Multi-word Contexts/Projects
How to handle `@waiting for` or `+Q3 Planning`?
- **Option A**: Require hyphens (`@waiting-for`, `+q3-planning`)
- **Option B**: Quote syntax (`@"waiting for"`, `+"Q3 Planning"`)
- **Option C**: Match by prefix (`@waiting` matches "waiting for")
- **Recommendation**: Option A (hyphens) - keeps parsing simple, consistent with other tools

### 3. Due Date Parsing
How sophisticated should date parsing be?
- **Simple**: `due:2025-01-15` (ISO only)
- **Medium**: `due:friday`, `due:tomorrow`, `due:next-week`
- **Complex**: `due:jan-15`, `due:3d` (3 days from now)
- **Recommendation**: Medium for MVP, expand later

### 4. Processing Page: Single-Item vs Sequential
Keep both modes (`/process/{id}` and `/process`)?
- Single-item useful when clicking from inbox
- Sequential useful for "process everything" sessions
- **Recommendation**: Keep both, same UI, just different navigation after confirm

### 5. What About Description Field?
Currently InboxItem has Title and Description. Does metadata parse from both?
- **Recommendation**: Parse from Title only. Description is often empty or contains extended notes.

---

## Dependencies

- **IR Design System** - Use existing IrCard, IrButton, IrInput components
- **Fluxor** - State management for processing state
- **FluentValidation** - Validate before entity creation
- **JS Interop** - Keyboard handling

---

## Success Metrics

1. **Processing speed**: Measure time-per-item before/after
2. **Keystroke efficiency**: Average keystrokes per item
3. **Suggestion accuracy**: How often users accept vs override suggestions
4. **Error rate**: Undo usage, incorrect categorization feedback

---

## References

- GTD methodology: David Allen's "Getting Things Done"
- Similar tools: Todoist quick-add, Things natural language input, OmniFocus quick entry
- Keyboard-first design: Superhuman email, Linear
