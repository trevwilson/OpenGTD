# Ink Depth Refined Design System Rollout

> **For Claude:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** Apply the Ink Depth Refined (IR) design system consistently across the entire OpenGTD, with specialized treatment for Process (wizard) and Weekly Review (dashboard) pages.

**Architecture:** The IR CSS is already complete in `app.css` (lines 3829+). We'll create Blazor wrapper components for reusability, update the layout shell, then systematically convert each page. Process and Weekly Review get theming but custom layouts suited to their workflows.

**Tech Stack:** Blazor Server, CSS (no preprocessor), Plus Jakarta Sans font

---

## Phase 1: Create IR Component Library

**Location:** `src/OpenGTD/Web/Components/IR/`

### Task 1.1: Core Wrapper Components

**Files:**
- Create: `src/OpenGTD/Web/Components/IR/IrPageWrapper.razor`
- Create: `src/OpenGTD/Web/Components/IR/IrHeader.razor`
- Create: `src/OpenGTD/Web/Components/IR/IrCardGrid.razor`

```razor
<!-- IrPageWrapper.razor -->
<div class="theme-ink-refined">
    @ChildContent
</div>
@code {
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
```

```razor
<!-- IrHeader.razor -->
<div class="ir-header">
    <h1>@Title</h1>
    @if (!string.IsNullOrEmpty(Subtitle))
    {
        <span class="ir-count">@Subtitle</span>
    }
</div>
@code {
    [Parameter] public string Title { get; set; } = "";
    [Parameter] public string? Subtitle { get; set; }
}
```

```razor
<!-- IrCardGrid.razor -->
<div class="ir-grid">
    @ChildContent
</div>
@code {
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
```

### Task 1.2: Card Component

**Files:**
- Create: `src/OpenGTD/Web/Components/IR/IrCard.razor`

Parameters: `Priority` (enum), `Title`, `Description`, `BadgeText`, `Tags` (RenderFragment), `OnComplete` (EventCallback)

### Task 1.3: Tab Components

**Files:**
- Create: `src/OpenGTD/Web/Components/IR/IrTabs.razor`
- Create: `src/OpenGTD/Web/Components/IR/IrTab.razor`

### Task 1.4: Filter Components

**Files:**
- Create: `src/OpenGTD/Web/Components/IR/IrFilters.razor`
- Create: `src/OpenGTD/Web/Components/IR/IrFilterGroup.razor`
- Create: `src/OpenGTD/Web/Components/IR/IrSelect.razor`

### Task 1.5: Button Component

**Files:**
- Create: `src/OpenGTD/Web/Components/IR/IrButton.razor`

Parameters: `Variant` (Primary|Secondary|Danger|Ghost|Success), `Size` (Normal|Small), `IsIcon`, `Disabled`, `OnClick`, `Type`

### Task 1.6: Modal Component

**Files:**
- Create: `src/OpenGTD/Web/Components/IR/IrModal.razor`

Parameters: `Title`, `Show`, `OnClose`, `Size`, `ChildContent`, `FooterContent`

### Task 1.7: Form Components

**Files:**
- Create: `src/OpenGTD/Web/Components/IR/IrInput.razor`
- Create: `src/OpenGTD/Web/Components/IR/IrTextarea.razor`
- Create: `src/OpenGTD/Web/Components/IR/IrFormGroup.razor`
- Create: `src/OpenGTD/Web/Components/IR/IrCheckbox.razor`

### Task 1.8: Utility Components

**Files:**
- Create: `src/OpenGTD/Web/Components/IR/IrBadge.razor`
- Create: `src/OpenGTD/Web/Components/IR/IrTag.razor`
- Create: `src/OpenGTD/Web/Components/IR/IrEmpty.razor`
- Create: `src/OpenGTD/Web/Components/IR/IrSpinner.razor`
- Create: `src/OpenGTD/Web/Components/IR/IrAlert.razor`

### Task 1.9: Register Components

**Files:**
- Modify: `src/OpenGTD/_Imports.razor`

Add: `@using OpenGTD.Web.Components.IR`

---

## Phase 2: Update Layout

### Task 2.1: MainLayout Update

**Files:**
- Modify: `src/OpenGTD/Web/Components/Layout/MainLayout.razor`
- Modify: `src/OpenGTD/Web/Components/Layout/MainLayout.razor.css`

**Changes:**
1. Wrap entire layout in `.theme-ink-refined`
2. Add `.ir-sidebar` class to sidebar div
3. Replace `.main-dark` with IR styling
4. Update `.top-row` to use IR header styling
5. Apply IR background to `.content`

### Task 2.2: NavMenu Update

**Files:**
- Modify: `src/OpenGTD/Web/Components/Layout/NavMenu.razor`
- Modify: `src/OpenGTD/Web/Components/Layout/NavMenu.razor.css`

**Changes:**
1. Update sidebar background to `--ir-bg` (#121215)
2. Style nav links with IR text colors
3. Update hover/active states to use `--ir-accent`
4. Style inbox badge with `--ir-danger`

### Task 2.3: Add IR Layout CSS

**Files:**
- Modify: `src/OpenGTD/wwwroot/app.css`

Add to IR section:
- `.ir-sidebar` styles
- `.ir-top-bar` styles
- Layout-specific IR overrides

---

## Phase 3: Convert List Pages

### Task 3.1: TasksPage (Template)

**Files:**
- Modify: `src/OpenGTD/Features/Actions/UI/TasksPage.razor`

**Changes:**
1. Replace `.theme-cards-v2` with `<IrPageWrapper>`
2. Replace header with `<IrHeader>`
3. Convert status tabs to `<IrTabs>`
4. Convert filter selects to `<IrFilterGroup>`
5. Convert cards to `<IrCard>` in `<IrCardGrid>`

### Task 3.2: NextActionsPage

**Files:**
- Modify: `src/OpenGTD/Features/Actions/UI/NextActionsPage.razor`

**Changes:**
1. Replace `.theme-terminal` wrapper with `<IrPageWrapper>`
2. Apply same pattern as TasksPage
3. Preserve filter state and OnChange events

### Task 3.3: InboxPage

**Files:**
- Modify: `src/OpenGTD/Features/Inbox/UI/InboxPage.razor`

**Changes:**
1. Replace `.theme-dense` with `<IrPageWrapper>`
2. Convert to card grid (consistent with other pages)
3. Cards show: title, type badge, source, captured date, quick actions

### Task 3.4: ProjectsPage

**Files:**
- Modify: `src/OpenGTD/Features/Projects/UI/ProjectsPage.razor`

**Changes:**
1. Wrap in `<IrPageWrapper>`
2. Convert Bootstrap tabs to `<IrTabs>`
3. Convert project cards to `<IrCard>` with progress indicators
4. Convert modal to `<IrModal>`

### Task 3.5: ProjectDetailPage

**Files:**
- Modify: `src/OpenGTD/Features/Projects/UI/ProjectDetailPage.razor`

**Changes:**
1. Wrap in `<IrPageWrapper>`
2. Style project info section with IR typography
3. Convert action list to `<IrCardGrid>`

### Task 3.6: ContextsPage

**Files:**
- Modify: `src/OpenGTD/Features/Contexts/UI/ContextsPage.razor`

**Changes:**
1. Wrap in `<IrPageWrapper>`
2. Convert to card grid for contexts
3. Convert modals to `<IrModal>`

### Task 3.7: SomedayMaybePage

**Files:**
- Modify: `src/OpenGTD/Features/SomedayMaybe/UI/SomedayMaybePage.razor`

**Changes:**
1. Wrap in `<IrPageWrapper>`
2. Convert list to `<IrCardGrid>`
3. Style category badges with `<IrBadge>`

### Task 3.8: Home Page

**Files:**
- Modify: `src/OpenGTD/Web/Components/Pages/Home.razor`

**Changes:**
1. Wrap in `<IrPageWrapper>`
2. Style welcome section with IR typography
3. Use IR buttons for CTAs

---

## Phase 4: Specialized Pages

### Task 4.1: ProcessPage - Wizard Components

**Files:**
- Create: `src/OpenGTD/Web/Components/IR/IrWizardProgress.razor`
- Create: `src/OpenGTD/Web/Components/IR/IrWizardStep.razor`
- Create: `src/OpenGTD/Web/Components/IR/IrDecisionCard.razor`

**IrWizardProgress:** Horizontal stepper showing current step in decision tree
**IrWizardStep:** Wrapper for each step's content
**IrDecisionCard:** Large decision buttons with title, description, icon

### Task 4.2: ProcessPage - Apply Theming

**Files:**
- Modify: `src/OpenGTD/Features/Processing/UI/ProcessPage.razor`

**Design:**
- Wrap in `<IrPageWrapper>` (theming only, NOT card grid)
- Add `<IrWizardProgress>` at top showing: Actionable? → Quick? → Type → Details
- Replace Bootstrap forms with IR form components
- Large decision buttons using `<IrDecisionCard>`
- Collapsible help text for novices (expand by default first time)
- Keyboard shortcut hints for power users (1/2/3 for choices)

**Adaptive UX:**
- Store user preference for "compact mode" in localStorage
- Compact mode: Minimal explanatory text, smaller buttons
- Full mode: Full GTD decision tree guidance

### Task 4.3: WeeklyReview - Dashboard Components

**Files:**
- Create: `src/OpenGTD/Web/Components/IR/IrMetricCard.razor`
- Create: `src/OpenGTD/Web/Components/IR/IrAccordion.razor`
- Create: `src/OpenGTD/Web/Components/IR/IrAccordionItem.razor`

**IrMetricCard:** Large number with label, color-coded status
**IrAccordion:** Expandable sections with IR styling
**IrAccordionItem:** Individual section with badge, expand/collapse

### Task 4.4: WeeklyReviewPage - Apply Theming

**Files:**
- Modify: `src/OpenGTD/Features/WeeklyReview/UI/WeeklyReviewPage.razor`

**Design:**
- Wrap in `<IrPageWrapper>` (theming only, NOT card grid)
- Header with last review date
- 4 `<IrMetricCard>` components for summary stats
- Replace Bootstrap accordion with `<IrAccordion>`
- Color-code by urgency: `--ir-danger` (overdue), `--ir-warning` (approaching), `--ir-success` (good)
- Replace modal with `<IrModal>`

---

## Phase 5: Modal Unification

### Task 5.1: EditActionModal

**Files:**
- Modify: `src/OpenGTD/Features/Actions/UI/EditActionModal.razor`

**Changes:**
1. Replace Bootstrap modal with `<IrModal>`
2. Convert all form inputs to IR components
3. Style dependency section with IR cards

---

## Phase 6: Cleanup

### Task 6.1: Remove Deprecated CSS

**Files:**
- Modify: `src/OpenGTD/wwwroot/app.css`

**Remove:**
- `.theme-terminal` and `.term-*` classes
- `.theme-cards-v2` and `.cv2-*` classes
- `.theme-dense` and `.dense-*` classes
- Other variant themes (warm-slate, frosted-layers, ember, editorial, soft-glow, ink-depth)
- Keep only `.theme-ink-refined` and `.ir-*` classes

### Task 6.2: Verify Font Loading

**Files:**
- Verify: `src/OpenGTD/Web/Components/App.razor`

Ensure Plus Jakarta Sans is loaded via Google Fonts or local file.

---

## Critical Files Summary

| File | Purpose |
|------|---------|
| `src/OpenGTD/wwwroot/app.css` (lines 3829+) | IR CSS definitions - reference for all styling |
| `src/OpenGTD/Web/Components/Layout/MainLayout.razor` | Root layout - applies theme globally |
| `src/OpenGTD/Features/Actions/UI/NextActionsPage.razor` | Primary task view - template for card pages |
| `src/OpenGTD/Features/Processing/UI/ProcessPage.razor` | Wizard workflow - needs IrWizard components |
| `src/OpenGTD/Features/WeeklyReview/UI/WeeklyReviewPage.razor` | Dashboard - needs IrMetricCard, IrAccordion |

---

## Implementation Order

```
Phase 1 (Components) → Phase 2 (Layout) → Phase 3.1 (TasksPage as template)
                                        → Phase 3.2-3.8 (Other list pages)
                                        → Phase 4.1-4.2 (ProcessPage)
                                        → Phase 4.3-4.4 (WeeklyReviewPage)
                                        → Phase 5 (Modals)
                                        → Phase 6 (Cleanup)
```

**Commit after each task** for easy rollback.

---

## Testing Checklist (per page)

- [ ] Page loads without console errors
- [ ] All buttons/links work
- [ ] Forms submit correctly
- [ ] Filters/tabs function
- [ ] Modals open/close
- [ ] Loading states display
- [ ] Empty states display
- [ ] Responsive at 640px breakpoint
- [ ] Keyboard navigation works
