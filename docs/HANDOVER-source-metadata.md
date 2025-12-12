# SourceMetadata Complex Type Implementation - COMPLETED

## Branch
`feature/preserve-inbox-metadata`

## Summary
Implemented source tracking metadata preservation when inbox items are converted to other entities, then delete the inbox item.

## What Was Done

### 1. Created SourceMetadata Complex Type
`src/GTDApp/Shared/SourceMetadata.cs` - An EF8 Complex Type (value object) with:
- `SourcePath`, `ExternalId`, `ExternalSource` properties
- `Empty` static property, `HasSourceInfo` computed property
- `From()` factory method

### 2. Added Source Property to Entities
All four destination entities now have `public SourceMetadata Source { get; set; } = new();`
- `ActionItem.cs`
- `Project.cs`
- `SomedayMaybeItem.cs`
- `ReferenceItem.cs`

### 3. Removed SourceInboxItemId FK
The old FK approach was replaced by SourceMetadata. Removed:
- `SourceInboxItemId` and `SourceInboxItem` navigation property from all four entities
- FK relationship configuration from `ActionItemConfiguration.cs`

### 4. Updated ProcessingService - DELETE Instead of Mark Processed
Each conversion method now:
1. Copies source metadata to the new entity via `SourceMetadata.From()`
2. Deletes the inbox item (instead of marking `IsProcessed = true`)

### 5. Removed InboxItem Processing Fields
Since inbox items are now deleted upon processing, removed:
- `IsProcessed`, `ProcessedAt`, `ProcessingOutcome`
- `ResultingActionItemId`, `ResultingProjectId`
- Related indexes

Updated all consumers (InboxService, InboxItemDto, ProcessingService, seed data, etc.)

### 6. Updated Test Infrastructure
- Switched from EF InMemory to SQLite in-memory (supports Complex Types)
- Updated TestDataBuilder to not use explicit IDs (let database generate them)
- Updated all 7 test files to use new patterns
- Added seed data clearing after `EnsureCreated()` to avoid conflicts

### 7. Created Migration
`20251212180931_SourceMetadataAndDeleteOnProcess` which:
- Adds `Source_SourcePath`, `Source_ExternalId`, `Source_ExternalSource` to all four entities
- Drops `SourceInboxItemId` from ActionItems, SomedayMaybeItems, ReferenceItems
- Drops processing columns from InboxItems
- Updates indexes appropriately

## Testing
All 169 tests pass with the new SQLite-based test infrastructure.

## Data Migration Note
The migration will drop existing `SourceInboxItemId` references and InboxItem processing columns. If there's existing data:
- `SourceInboxItemId` references will be lost (but these were rarely populated in practice)
- Processed inbox items will have their processing status lost (they remain in the database)

For production, you may want to:
1. Run a script to delete already-processed inbox items before migrating
2. Or keep processed items around (they just won't have processing metadata anymore)

## Key Files
- `src/GTDApp/Shared/SourceMetadata.cs` - The Complex Type
- `src/GTDApp/Features/Processing/ProcessingService.cs` - Conversion logic
- `src/GTDApp/Infrastructure/Migrations/20251212180931_SourceMetadataAndDeleteOnProcess.cs` - Migration
- `tests/GTDApp.Tests/Helpers/TestDbContextFactory.cs` - SQLite test infrastructure

## References
- [EF Core Complex Types](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-8.0/whatsnew#value-objects-using-complex-types)
