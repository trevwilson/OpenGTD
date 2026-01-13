# Design Exploration Notes

## Guiding Principles

1. **Form follows function** - Usability first, beauty as a result of good design
2. **Information density** - Power users want to see more, not less
3. **Strong identity** - The app should feel distinctive, not generic Bootstrap
4. **Actions should be discoverable** - Don't hide important interactions behind hover states
5. **Color as communication** - Use color semantically, not just decoratively

## Feedback Log

### Round 1 Feedback (Dark Terminal + Dense Table)

**What works:**
- Dark theme creates strong identity
- Colors for metadata = functional + beautiful
- Font size ratios for hierarchy (could push further)
- Priority indicators on left side - instant visual scan
- Density focus
- Checkboxes signaling bulk actions possible

**What doesn't work:**
- Overly-stylized terminal aesthetic (lowercase, underscores) = "trying too hard"
- Hidden hover actions - discoverability problem
- Dead space in both designs - not using full canvas

**Ideas to explore:**
- Cards UI - use both horizontal AND vertical space
- Push font hierarchy further
- Keep actions visible but compact
- Strong identity without being gimmicky

### Round 2 Feedback (Cards, Kanban, Zen, Color-Driven)

**Winner: Cards layout** - "far and away the best"

**Cards feedback:**
- Done/Edit buttons too visually dominating
- Consider click-to-edit or inline editing instead of explicit buttons
- Less rounded corners preferred (terminal's 4-6px vs cards' 12px)
- Will need filters and sorting

**Zen/Minimal:** Liked the look but not right for this app (power-user focus)

**Kanban/Color-Driven:** Not selected for further iteration

## Design Directions Explored

### Direction A: Dark Terminal (Next Actions)
- Dark bg, monospace fonts, semantic tag colors
- TOO stylized with lowercase/underscores - "trying too hard"
- Good: color usage, priority indicators, contrast, density

### Direction B: Dense Table (Inbox)
- Table layout, 25+ items visible
- Hidden hover actions = bad (discoverability)
- Good: density, smart date formatting, bulk select, checkboxes

### Direction C: Cards Layout ★ SELECTED
- Grid of cards using horizontal + vertical space
- Dark theme with color-coded tags
- Visible action buttons (Done/Edit)
- Issues: buttons too dominant, corners too round

### Direction D: Kanban/Columns
- Actions grouped by context in columns
- Light theme, familiar Trello-like pattern
- Not selected - less information dense than cards

### Direction E: Minimal/Zen
- Serif typography, centered layout, generous whitespace
- Circle checkboxes, yellow highlight for priority
- Beautiful but wrong vibe for power-user GTD app

### Direction F: Color-Driven
- Color stripe on left = context (primary organizer)
- Legend teaches the color system
- Interesting concept but cards won out

### Direction G: Refined Cards v2 (All Tasks) ★ CURRENT
Building on Cards with all feedback incorporated:

**Changes from v1:**
- Subtler completion action (small checkbox, not button)
- Click card to edit (no explicit Edit button)
- Tighter corners (6px vs 12px)
- Added filters (Context, Priority, Energy)
- Added sorting (Priority, Deadline, Created, Title)
- Left border accent for high-priority (3px red line)
- Refined badge styling (smaller, uppercase, muted backgrounds)
- Better font hierarchy

**Color system:**
- Blue: Context tags
- Purple: Project tags
- Yellow/Orange: Deadline (yellow if upcoming, red if urgent/overdue)
- Green: "Next" badge, completion checkbox
- Red: High priority border, urgent deadlines, blocked badge
- Gray: Muted metadata (time estimates, energy level)

## Emerging Design Language

### Typography
- System font stack (-apple-system, BlinkMacSystemFont, 'Segoe UI')
- Title: 0.9375rem (15px), weight 500
- Description: 0.8125rem (13px), secondary color
- Tags/badges: 0.75rem (12px), muted
- Labels: 0.6875rem (11px), uppercase, letter-spacing

### Spacing
- Card padding: 1rem
- Grid gap: 0.75rem
- Tag gap: 0.375rem
- Consistent 4px base unit

### Colors (Dark Theme)
```
Background:     #13151a
Surface:        #1c1f26
Surface hover:  #252830
Border:         #2d3139
Text:           #f0f0f0
Text secondary: #a0a4ab
Text muted:     #6b7280
Accent (blue):  #60a5fa
Success:        #4ade80
Warning:        #fbbf24
Danger:         #f87171
Purple:         #c4b5fd
```

### Border Radius
- Cards: 6px (not too round, not too sharp)
- Badges/tags: 3px
- Inputs/selects: 4px

### Interactive Patterns
- Cards are clickable (opens detail/edit view)
- Checkbox for completion (positioned left, compact)
- Hover reveals checkmark in checkbox
- High-priority items get left border accent
- Filters inline with content, not in collapsible panel

## Open Questions

1. **Detail/Edit view** - Modal? Slide-over panel? Separate page?
2. **Bulk actions** - How to select multiple cards? Shift-click? Checkbox mode?
3. **Keyboard navigation** - j/k to move, x to complete, e to edit?
4. **Empty states** - How to make them feel intentional, not broken?
5. **Responsive behavior** - How many columns at different breakpoints?
6. **Sidebar integration** - Current purple sidebar clashes with dark content area

## Recent Changes (Round 3)

### Layout Integration
- Page title moved to top bar via `PageHeaderService`
- Dark theme now covers entire main content area (excluding navbar)
- Top bar shows page title + task count in dark theme style

### Complete Button Redesign
- Removed left-side checkbox (looked like multi-select)
- Added green checkmark button (✓) in bottom-right of each card
- Subtle green background, fills solid on hover
- Native tooltip: "Mark as complete"

### Tag Contrast Improvements
- Energy tags (low/medium/high): cyan color (`--cv2-cyan`)
- Time tags (~30m): lighter secondary color
- Tags row has right padding to avoid overlapping complete button

### Test Data
- Added "UI Testing" seed option with 40 inbox items, 31 tasks
- Maximum variety for design iteration

## Technical Notes

- Bootstrap available but moving away from defaults
- Using CSS custom properties for theming
- Scoped styles via theme class (`.theme-cards-v2`)

## Files Modified

- `src/OpenGTD/wwwroot/app.css` - All prototype styles
- `src/OpenGTD/Features/Actions/UI/TasksPage.razor` - Cards v2 implementation
- `src/OpenGTD/Features/Actions/UI/NextActionsPage.razor` - Terminal theme (prototype)
- `src/OpenGTD/Features/Inbox/UI/InboxPage.razor` - Dense table (prototype)
- `src/OpenGTD/Features/Admin/UI/DesignShowcasePage.razor` - Showcase page for comparing directions
