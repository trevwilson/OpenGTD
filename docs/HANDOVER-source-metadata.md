# Handover: SourceMetadata Complex Type Implementation

## Current Branch
`feature/preserve-inbox-metadata`

## Goal
Implement source tracking metadata preservation when inbox items are converted to other entities (ActionItem, Project, SomedayMaybeItem, ReferenceItem), then delete the inbox item.

## Design Decision: Complex Types
After research and discussion, we chose EF8 Complex Types over:
- **Inheritance** - Wrong semantic (entities aren't related)
- **Simple duplication** - Works but no grouping/type safety
- **Owned Entity Types** - More overhead, designed for different use case

Complex Types are value objects with no identity - perfect for "source metadata".

## What's Been Done

### 1. Created SourceMetadata Complex Type
`src/GTDApp/Shared/SourceMetadata.cs` - A record with:
- `SourcePath`, `ExternalId`, `ExternalSource` properties
- `Empty` static property
- `HasSourceInfo` computed property
- `From()` factory method

### 2. Added Source Property to Entities
- `ActionItem.cs` - Added `public SourceMetadata Source { get; set; } = new();`
- `Project.cs` - Same
- `SomedayMaybeItem.cs` - Same
- `ReferenceItem.cs` - Same

### 3. Updated Entity Configurations
Added `builder.ComplexProperty()` configuration to:
- `ActionItemConfiguration.cs`
- `ProjectConfiguration.cs`
- `SomedayMaybeItemConfiguration.cs`
- `ReferenceItemConfiguration.cs`

### 4. Removed SourceInboxItemId FK
The old FK approach was replaced by SourceMetadata. Removed from:
- All four entities (ActionItem, Project, SomedayMaybeItem, ReferenceItem)
- ActionItemConfiguration.cs FK relationship
- ComprehensiveSeedData.cs

### 5. Updated ProcessingService - DELETE Instead of Mark Processed
Each conversion method now:
1. Copies source metadata to the new entity
2. Deletes the inbox item (instead of marking IsProcessed = true)

### 6. Removed InboxItem Processing Fields
Since inbox items are now deleted upon processing, these fields were removed:
- `IsProcessed`
- `ProcessedAt`
- `ProcessingOutcome` (property, not the enum)
- `ResultingActionItemId`
- `ResultingProjectId`

Updated all consumers:
- `InboxItemConfiguration.cs` - Removed index on IsProcessed
- `InboxItemDto.cs` - Removed IsProcessed
- `InboxService.cs` - Removed IsProcessed filtering (all items = unprocessed)
- `ProcessingService.cs` - Removed IsProcessed checks
- `DatabaseSeeder.cs` - Simplified count query
- `Home.razor` - Simplified count query
- Seed data files - Removed processing-related fields

## What Still Needs to Be Done

### 1. Fix Test Infrastructure
Tests currently use InMemory provider which doesn't support Complex Types. The infrastructure has been partially updated to use SQLite:

**TestDbContextFactory.cs** - Updated to use SQLite with shared cache
**TestDataBuilder.cs** - Updated to remove explicit ID parameters

The test files need updating to use the new signatures:
- `ActionServiceTests.cs`
- `ProjectServiceTests.cs`
- `ContextServiceTests.cs`
- `InboxServiceTests.cs`
- `ProcessingServiceTests.cs`
- `AttachmentServiceTests.cs`
- `SomedayMaybeServiceTests.cs`

Pattern change needed:
```csharp
// Old (broken with SQLite):
var action = TestDataBuilder.CreateActionItem(1, "Title", ActionItemStatus.Active);

// New (works with SQLite):
var action = TestDataBuilder.CreateActionItem("Title", status: ActionItemStatus.Active);
```

Key changes for tests:
- Remove explicit IDs from entity creation
- Call `SaveChangesAsync()` before referencing entity IDs (for FK relationships)
- Use `entity.Id` instead of hardcoded IDs in assertions and FindAsync calls

This is actually MORE realistic since production code works the same way.

### 2. Update ProcessingServiceTests
Tests that check `IsProcessed` state need to be updated to verify the inbox item was deleted instead.

### 3. Create Migration
After all entity changes are finalized and tests pass, create a database migration.

## Key Files
- `src/GTDApp/Shared/SourceMetadata.cs` - The Complex Type
- `src/GTDApp/Features/Processing/ProcessingService.cs` - Conversion logic
- `src/GTDApp/Features/*/Entity.cs` - Entities with Source property
- `src/GTDApp/Features/*/EntityConfiguration.cs` - EF configurations
- `tests/GTDApp.Tests/Helpers/TestDbContextFactory.cs` - Test DB setup
- `tests/GTDApp.Tests/Helpers/TestDataBuilder.cs` - Test data creation

## References
- [EF Core Complex Types](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-8.0/whatsnew#value-objects-using-complex-types)
- [GitHub Issue #31464](https://github.com/dotnet/efcore/issues/31464) - InMemory provider Complex Type limitations
