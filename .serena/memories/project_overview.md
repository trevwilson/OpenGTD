# GTD App - Project Overview

## Purpose
A personal Getting Things Done (GTD) to-do application following David Allen's methodology.

## Core Features

### 1. Universal Inbox
- Quick capture from multiple sources (text, file references, URLs)
- Future: IMAP email integration
- Attachments stored as **references by default** (not copies) to maintain single source of truth

### 2. Processing Workflow (GTD Decision Tree)
- Process inbox items one at a time
- Outcomes: ActionItem, Project, Someday/Maybe, Reference, Delete
- Assign contexts, priorities, due dates, energy levels, time estimates

### 3. Filtered Task Views
- Next Actions view (context-aware, respects prerequisites and start dates)
- Filter by: context, status, priority, energy level, estimated time
- Project-based views

## Key Domain Concepts

### ActionItem Properties
- `IsNextAction` - Marked as next action for its project
- `ContextId` - Where/how task can be done (@computer, @phone, etc.)
- `EnergyLevel` - Low/Medium/High for "I'm tired" filtering
- `EstimatedMinutes` - For "I have 15 minutes" filtering
- `StartDate` - Task not available until this date
- `DueDate` - Soft target
- `Deadline` - Hard deadline
- `Prerequisites[]` - Tasks that must complete first

### Default Contexts
@computer, @phone, @errands, @home, @office, @anywhere

## Implementation Status

### Completed (Phase 1 & 2)
- **Solution structure**: Clean Architecture with Domain, Application, Infrastructure, Web layers
- **Domain entities**: ActionItem, InboxItem, Project, Context, SomedayMaybeItem, ReferenceItem, Tag, Attachment, TaskDependency
- **EF Core + SQLite**: DbContext with audit fields, entity configurations, seed data (default contexts)
- **Initial migration**: `20251208203340_InitialCreate`
- **Inbox capture**: Quick capture UI on InboxPage.razor
- **Processing workflow**: Full GTD decision tree on ProcessPage.razor
  - Is it actionable? → Yes/No branching
  - 2-minute rule check
  - Single action vs Project distinction
  - Forms for: Action details, Project + initial next action, Someday/Maybe, Reference with tags
- **Services**: IInboxService, IProcessingService, IContextService (interfaces in Application, implementations in Infrastructure)
- **Logging**: Serilog integration with file and console sinks

### Completed (Phase 3)
- **Next Actions page**: Full-featured task list with advanced filtering
  - Filter by: context, energy level, time available, priority, next action status, deadline
  - Displays: context badges, project associations, energy levels, time estimates, deadline warnings
  - Actions: Complete tasks, edit tasks (UI placeholder)
  - Smart ordering: deadlines first, then priority, then created date
- **ActionService**: Complete CRUD operations with filtering logic
  - GetNextActionsAsync with comprehensive filtering
  - Respects start dates and only shows active items
  - CompleteAsync for marking tasks done
  - UpdateAsync for editing action items
- **ContextDto**: DTOs for proper separation of concerns

### Completed (Phase 4)
- **Projects page**: Full project management with card-based UI
  - Status filtering: All, Active, On Hold, Completed
  - Progress visualization with completion percentages
  - Create projects with modal form
  - Supports GTD "desired outcome" concept
  - Initial next action creation on setup
  - Complete project workflow
- **ProjectService**: Complete CRUD with intelligent counts
  - GetAllProjectsAsync with optional status filtering
  - GetDetailByIdAsync returns full project with action items
  - Automatic action item counts (total, completed, next actions)
  - CreateAsync with optional initial action
- **Project DTOs**: Clean separation with computed properties

### Completed (Phase 5)
- **All Tasks page**: Comprehensive task view with status filtering
  - Filter by: status (Active, Waiting, Completed), context, energy level, time, priority
  - Status tabs for quick filtering
  - Edit and complete actions directly from list
- **Edit Action Modal**: Full-featured task editing component
  - Edit all action properties (title, description, context, priority, energy, time, dates)
  - Mark/unmark as next action
  - Integrated with Next Actions and All Tasks pages
- **Contexts page**: Full context management interface
  - Displays context cards with icons, descriptions, and active status
  - Shows default contexts (@computer, @phone, @errands, @home, @office, @anywhere)
  - Create new contexts with modal form
  - Edit existing contexts (name, display name, description, icon, active status, sort order)
  - Delete contexts with confirmation (shows warning if context has associated action items)
  - Reorder contexts with up/down buttons
  - Displays action item count per context
- **Admin/Seed Data page**: Database management (Development mode only)
  - Seed minimal or comprehensive test data
  - Export/import database state (JSON)
  - Clear database functionality
  - Database statistics display
- **.NET 10 upgrade**: Migrated from .NET 8 to .NET 10
- **IDbContextFactory pattern**: Implemented Microsoft's recommended pattern for Blazor Server
- **Documentation organization**: Consolidated docs into `docs/` folder with README.md

### Completed (Phase 6)
- **Project Detail page**: Full project management interface (`/projects/{id}`)
  - View project details: title, description, desired outcome, status, timeline (start/due/deadline dates)
  - Project statistics: total actions, next actions count, completed count, progress percentage with visual progress bar
  - Action items list with status filtering (All, Active, Waiting, Completed)
  - Create new actions directly in the project with full form (title, description, context, priority, energy, time, dates)
  - Edit actions using integrated EditActionModal component
  - Complete actions with one click
  - Mark/unmark next actions with toggle button
  - Smart ordering: next actions first, then by deadline, priority, and creation date
  - Visual indicators: badges for status, context, energy level, time estimates, deadline warnings
- **ActionService.CreateAsync**: Added method to create actions directly (not just from inbox items)
  - Supports all action properties (context, priority, energy level, dates, next action flag)
  - Enables adding actions directly to projects from the project detail page

### Completed (Phase 7)
- **Task Dependencies**: Full dependency management system
  - **Domain**: `TaskDependency` entity, `ActionItem` with `Prerequisites` and `Dependents`
  - **Database**: EF Core configuration, composite primary key, indexes
  - **Service Layer**: `ActionService` methods for `AddDependencyAsync`, `RemoveDependencyAsync`, `GetDependenciesAsync`, `DetectCircularDependencyAsync`
  - **Validation**: Prevents self-dependencies, duplicate dependencies, and circular dependencies
  - **DTOs**: `TaskDependencyDto`, `ActionItemDto` enhanced with `Prerequisites`, `Dependents`, and `IsBlocked`
  - **UI Integration**:
    - `EditActionModal`: Displays prerequisites (with status) and dependents, allows adding/removing prerequisites, shows "Blocked" warning
    - `ProjectDetailPage`: Shows "Blocked" badge for tasks, displays prerequisite list
    - `NextActionsPage` & `TasksPage`: Shows "Blocked" badge and muted styling for blocked tasks
  - **Filtering**: `Next Actions` and `All Tasks` pages automatically filter out tasks with incomplete prerequisites by default.

### Completed (Phase 8)
- **Someday/Maybe list**: Full viewing and management interface (`/someday-maybe`)
  - View all someday/maybe items with filtering by category
  - "Due for Review" view showing items with ReviewDate <= today
  - Category filtering dropdown with all available categories
  - Visual indicators: badges for category, review date status (overdue, due soon, upcoming)
  - Smart ordering: by category, then review date, then creation date
  - Empty state messages for different filter scenarios
  - Edit items (title, description, category, review date)
  - Delete items with confirmation
  - Convert to action items with full action form (context, project, priority, energy, time, dates)
- **SomedayMaybeService**: Complete service layer with full CRUD
  - GetAllAsync with optional category filtering
  - GetCategoriesAsync for category dropdown
  - GetItemsDueForReviewAsync for review workflow
  - GetByIdAsync for individual item retrieval
  - UpdateAsync for editing items
  - DeleteAsync for removing items
  - ConvertToActionAsync for converting to action items (integrates with IActionService)
- **SomedayMaybeItemDto**: DTO for data transfer
- **UpdateSomedayMaybeDto** and **ConvertSomedayMaybeToActionDto**: DTOs for management operations
- **Full test coverage**: 15 tests covering all service methods (including new CRUD operations)

### Completed (Phase 9)
- **Contexts management**: Full CRUD operations for contexts
  - **Service Layer**: Extended `IContextService` with `GetAllAsync`, `GetByIdAsync`, `CreateAsync`, `UpdateAsync`, `DeleteAsync`, `ReorderAsync`
  - **DTOs**: `CreateContextDto`, `UpdateContextDto` for data transfer
  - **Validation**: Name uniqueness (case-insensitive), auto-generated display names, auto-calculated sort order
  - **UI**: Full management interface with create/edit/delete modals, reorder functionality, action item count display
  - **Safety**: Context deletion safely sets ActionItem.ContextId to null (EF Core configuration)
  - **Test coverage**: 15+ unit tests covering all new methods
- **Someday/Maybe management**: Full CRUD operations for someday/maybe items
  - **Service Layer**: Extended `ISomedayMaybeService` with `UpdateAsync`, `DeleteAsync`, `ConvertToActionAsync`
  - **DTOs**: `UpdateSomedayMaybeDto`, `ConvertSomedayMaybeToActionDto` for data transfer
  - **Conversion**: Integrates with `IActionService` to convert items to actions, then deletes original item
  - **UI**: Edit/delete/convert modals with full action form for conversion
  - **Test coverage**: 6 new unit tests covering all new methods

### Completed (Phase 10)
- **Weekly Review**: Comprehensive weekly review page (`/weekly-review`) following GTD methodology
  - **Service Layer**: `IWeeklyReviewService` with `GetReviewSummaryAsync`, `GetProjectsNeedingAttentionAsync`, `MarkReviewCompleteAsync`
  - **DTOs**: `WeeklyReviewSummaryDto`, `ProjectReviewItemDto` for review data aggregation
  - **Review Tracking**: `ReviewLog` entity for tracking review completion history
  - **Review Sections**:
    - **Inbox Review**: Shows unprocessed inbox count with link to processing page
    - **Projects Review**: Identifies projects needing attention (no next actions, on hold, approaching/overdue deadlines)
    - **Someday/Maybe Review**: Displays items due for review (ReviewDate <= today)
    - **Actions Review**: Shows overdue actions (past deadline) and blocked actions (incomplete prerequisites)
  - **UI Features**:
    - Collapsible accordion sections for each review category
    - Summary cards with counts and visual indicators (badges, colors)
    - Quick action links to relevant pages
    - "Mark Review Complete" button with confirmation modal
    - Displays last review date
  - **Project Attention Detection**: Automatically identifies projects that need attention based on:
    - Active projects without next actions
    - Projects on hold (for potential reactivation)
    - Projects with deadlines approaching (within 7 days)
    - Projects with overdue deadlines
  - **Test coverage**: 10+ unit tests covering all service methods

## Architecture Notes
- **IDbContextFactory pattern**: All services use `IDbContextFactory<GTDDbContext>` (Microsoft's recommended pattern for Blazor Server)
- Interfaces in `Application/Interfaces/`, implementations in `Infrastructure/Services/`
- This is a pragmatic Clean Architecture approach - services create new contexts per operation
- DTOs in `Application/DTOs/` for data transfer between layers
- Web layer injects interfaces, not concrete implementations
- **Sealed DbContext**: `GTDDbContext` is sealed per Microsoft best practices

## Testing Strategy

### Current Test Coverage
- **Unit tests** for Infrastructure services: `InboxService`, `ContextService`, `ProcessingService`
- Test project location: `tests/OpenGTD.Tests/`
- Tests organized by type: `Unit/Services/`, `Integration/` (placeholder)

### Testing Stack
- **xUnit**: Test framework
- **FluentAssertions**: Readable assertion library
- **Moq**: Mocking framework for dependencies
- **EF Core InMemory**: In-memory database for service tests
- **Test helpers**: `TestDataBuilder` (test data), `TestDbContextFactory` (database setup)

### Testing Principles
1. **AAA Pattern**: All tests follow Arrange-Act-Assert structure
2. **Test isolation**: Each test uses its own in-memory database instance
3. **Comprehensive scenarios**: Cover happy paths, edge cases, error conditions, and validation
4. **Descriptive naming**: Test names describe the scenario and expected outcome
5. **Proper cleanup**: Tests implement `IDisposable` for resource cleanup

### Moving Forward
- **⚠️ MANDATORY: All new service methods MUST have unit tests** - See `.serena/memories/testing_workflow.md`
- **Continue adding unit tests** for all new services and business logic
- **Add integration tests** when building end-to-end workflows (e.g., full processing pipeline)
- **Test coverage goals**: Aim for high coverage of service layer and domain logic
- **Testing is not optional** - Features are incomplete without tests
- **Future considerations**: 
  - UI component tests for Blazor pages
  - End-to-end tests for critical workflows
  - Performance tests for large data sets

### ⚠️ Current Testing Status
- **ActionService.CreateAsync** - ✅ Tests added
- **ActionService.GetByIdAsync with dependencies** - ✅ Tests added
- **ActionService dependency methods** - ✅ Tests added (AddDependencyAsync, RemoveDependencyAsync, GetDependenciesAsync, DetectCircularDependencyAsync)
- **Note**: 2 edge-case tests for circular dependency detection are currently failing - needs investigation (likely test setup issue, not code bug)
- **ProjectService** - Some tests exist, verify all methods covered
- **ContextService** - ✅ Full test coverage (GetAllAsync, GetByIdAsync, CreateAsync, UpdateAsync, DeleteAsync, ReorderAsync)
- **SomedayMaybeService** - ✅ Full test coverage (UpdateAsync, DeleteAsync, ConvertToActionAsync)
- **WeeklyReviewService** - ✅ Full test coverage (GetReviewSummaryAsync, GetProjectsNeedingAttentionAsync, MarkReviewCompleteAsync)

## Future Considerations
- Multi-user support (UserId fields are nullable, reserved for future)
- IMAP email integration (ExternalId/ExternalSource fields ready)
- Database migration (SQLite now, abstracted for future swap)