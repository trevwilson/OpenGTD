# Vertical Slice Architecture Migration Status

## Completed Migrations

### 1. Contexts Feature ✅
**Location:** `src/GTDApp/Features/Contexts/`

Migrated files:
- `ContextDto.cs` - Namespace: `GTDApp.Features.Contexts`
- `CreateContextDto.cs` - Namespace: `GTDApp.Features.Contexts`
- `UpdateContextDto.cs` - Namespace: `GTDApp.Features.Contexts`
- `IContextService.cs` - Namespace: `GTDApp.Features.Contexts`
- `ContextService.cs` - Namespace: `GTDApp.Features.Contexts`
  - Updated usings: `GTDApp.Shared.Exceptions`, `GTDApp.Shared.Persistence`
- `ContextConfiguration.cs` - Namespace: `GTDApp.Features.Contexts`
- `UI/ContextsPage.razor` - Updated to use feature namespaces

### 2. Attachments Feature ✅
**Location:** `src/GTDApp/Features/Attachments/`

Migrated files:
- `AttachmentConfiguration.cs` - Namespace: `GTDApp.Features.Attachments`
  - Added cross-feature usings: `GTDApp.Features.Actions`, `GTDApp.Features.Inbox`, `GTDApp.Features.Projects`

### 3. Reference Feature ✅
**Location:** `src/GTDApp/Features/Reference/`

Migrated files:
- `ReferenceItemConfiguration.cs` - Namespace: `GTDApp.Features.Reference`
- `TagConfiguration.cs` - Namespace: `GTDApp.Features.Reference`
- `ReferenceTagConfiguration.cs` - Namespace: `GTDApp.Features.Reference`

### 4. Actions Feature (PARTIAL) ⚠️
**Location:** `src/GTDApp/Features/Actions/`

Migrated files:
- ✅ `ActionItemDto.cs` - Namespace: `GTDApp.Features.Actions`
- ✅ `ActionFilterDto.cs` - Namespace: `GTDApp.Features.Actions`
- ✅ `TaskDependencyDto.cs` - Namespace: `GTDApp.Features.Actions`
- ✅ `IActionService.cs` - Namespace: `GTDApp.Features.Actions`
- ✅ `ActionService.cs` - Namespace: `GTDApp.Features.Actions`
  - Updated usings: `GTDApp.Shared.Exceptions`, `GTDApp.Shared.Persistence`
- ✅ `ActionItemConfiguration.cs` - Namespace: `GTDApp.Features.Actions`
  - Added cross-feature usings: `GTDApp.Features.Contexts`, `GTDApp.Features.Inbox`, `GTDApp.Features.Projects`
- ✅ `TaskDependencyConfiguration.cs` - Namespace: `GTDApp.Features.Actions`
- ✅ `UI/EditActionModal.razor` - Updated to use feature namespaces

**Still needs migration:**
- ❌ `UI/NextActionsPage.razor` - From: `src/GTDApp.Web/Components/Features/Actions/NextActionsPage.razor`
- ❌ `UI/TasksPage.razor` - From: `src/GTDApp.Web/Components/Features/Tasks/TasksPage.razor`

## Pending Migrations

### 5. Projects Feature ❌
**Location:** `src/GTDApp/Features/Projects/`

Files to migrate:
- `ProjectDto.cs` - From: `src/GTDApp.Application/DTOs/ProjectDto.cs`
- `ProjectDetailDto.cs` - From: `src/GTDApp.Application/DTOs/ProjectDetailDto.cs`
- `CreateProjectDto.cs` - From: `src/GTDApp.Application/DTOs/CreateProjectDto.cs`
- `UpdateProjectDto.cs` - From: `src/GTDApp.Application/DTOs/UpdateProjectDto.cs`
- `IProjectService.cs` - From: `src/GTDApp.Application/Interfaces/IProjectService.cs`
- `ProjectService.cs` - From: `src/GTDApp.Infrastructure/Services/ProjectService.cs`
- `ProjectConfiguration.cs` - From: `src/GTDApp.Infrastructure/Persistence/Configurations/ProjectConfiguration.cs`
- `UI/ProjectsPage.razor` - From: `src/GTDApp.Web/Components/Features/Projects/ProjectsPage.razor`
- `UI/ProjectDetailPage.razor` - From: `src/GTDApp.Web/Components/Features/Projects/ProjectDetailPage.razor`

Required namespace changes:
- Namespace: `GTDApp.Features.Projects`
- Cross-feature usings: `GTDApp.Features.Actions` (for ActionItems relationship)
- Shared usings: `GTDApp.Shared.Exceptions`, `GTDApp.Shared.Persistence`

### 6. SomedayMaybe Feature ❌
**Location:** `src/GTDApp/Features/SomedayMaybe/`

Files to migrate:
- `SomedayMaybeItemDto.cs` - From: `src/GTDApp.Application/DTOs/SomedayMaybeItemDto.cs`
- `UpdateSomedayMaybeDto.cs` - From: `src/GTDApp.Application/DTOs/UpdateSomedayMaybeDto.cs`
- `ConvertSomedayMaybeToActionDto.cs` - From: `src/GTDApp.Application/DTOs/ConvertSomedayMaybeToActionDto.cs`
- `ISomedayMaybeService.cs` - From: `src/GTDApp.Application/Interfaces/ISomedayMaybeService.cs`
- `SomedayMaybeService.cs` - From: `src/GTDApp.Infrastructure/Services/SomedayMaybeService.cs`
- `SomedayMaybeItemConfiguration.cs` - From: `src/GTDApp.Infrastructure/Persistence/Configurations/SomedayMaybeItemConfiguration.cs`
- `UI/SomedayMaybePage.razor` - From: `src/GTDApp.Web/Components/Features/SomedayMaybe/SomedayMaybePage.razor`

Required namespace changes:
- Namespace: `GTDApp.Features.SomedayMaybe`
- Cross-feature usings: `GTDApp.Features.Actions` (for conversion to actions)
- Shared usings: `GTDApp.Shared.Exceptions`, `GTDApp.Shared.Persistence`

### 7. Processing Feature ❌
**Location:** `src/GTDApp/Features/Processing/`

Files to migrate:
- `ProcessingResultDto.cs` - From: `src/GTDApp.Application/DTOs/ProcessingResultDto.cs`
- `ConvertToActionDto.cs` - From: `src/GTDApp.Application/DTOs/ConvertToActionDto.cs`
- `ConvertToProjectDto.cs` - From: `src/GTDApp.Application/DTOs/ConvertToProjectDto.cs`
- `ConvertToReferenceDto.cs` - From: `src/GTDApp.Application/DTOs/ConvertToReferenceDto.cs`
- `ConvertToSomedayMaybeDto.cs` - From: `src/GTDApp.Application/DTOs/ConvertToSomedayMaybeDto.cs`
- `IProcessingService.cs` - From: `src/GTDApp.Application/Interfaces/IProcessingService.cs`
- `ProcessingService.cs` - From: `src/GTDApp.Infrastructure/Services/ProcessingService.cs`
- `UI/ProcessPage.razor` - From: `src/GTDApp.Web/Components/Features/Processing/ProcessPage.razor`

Required namespace changes:
- Namespace: `GTDApp.Features.Processing`
- Cross-feature usings: `GTDApp.Features.Inbox`, `GTDApp.Features.Actions`, `GTDApp.Features.Projects`, `GTDApp.Features.Reference`, `GTDApp.Features.SomedayMaybe`
- Shared usings: `GTDApp.Shared.Exceptions`, `GTDApp.Shared.Persistence`

### 8. WeeklyReview Feature ❌
**Location:** `src/GTDApp/Features/WeeklyReview/`

Files to migrate:
- `WeeklyReviewSummaryDto.cs` - From: `src/GTDApp.Application/DTOs/WeeklyReviewSummaryDto.cs`
- `ProjectReviewItemDto.cs` - From: `src/GTDApp.Application/DTOs/ProjectReviewItemDto.cs`
- `IWeeklyReviewService.cs` - From: `src/GTDApp.Application/Interfaces/IWeeklyReviewService.cs`
- `WeeklyReviewService.cs` - From: `src/GTDApp.Infrastructure/Services/WeeklyReviewService.cs`
- `ReviewLogConfiguration.cs` - From: `src/GTDApp.Infrastructure/Persistence/Configurations/ReviewLogConfiguration.cs`
- `UI/WeeklyReviewPage.razor` - From: `src/GTDApp.Web/Components/Features/WeeklyReview/WeeklyReviewPage.razor`

Required namespace changes:
- Namespace: `GTDApp.Features.WeeklyReview`
- Cross-feature usings: `GTDApp.Features.Projects`, `GTDApp.Features.Actions`
- Shared usings: `GTDApp.Shared.Exceptions`, `GTDApp.Shared.Persistence`

### 9. Admin Feature ❌
**Location:** `src/GTDApp/Features/Admin/`

Files to migrate:
- `DatabaseSeeder.cs` - From: `src/GTDApp.Infrastructure/Services/DatabaseSeeder.cs`
- `ComprehensiveSeedData.cs` - From: `src/GTDApp.Infrastructure/SeedData/ComprehensiveSeedData.cs`
- `MinimalSeedData.cs` - From: `src/GTDApp.Infrastructure/SeedData/MinimalSeedData.cs`
- `UI/SeedDataPage.razor` - From: `src/GTDApp.Web/Components/Features/Admin/SeedDataPage.razor`

Required namespace changes:
- Namespace: `GTDApp.Features.Admin`
- Cross-feature usings: Multiple features referenced in seed data
- Shared usings: `GTDApp.Shared.Persistence`

## Migration Pattern

For each file type, follow these patterns:

### DTOs
```csharp
// Old
namespace GTDApp.Application.DTOs;

// New
namespace GTDApp.Features.{FeatureName};
```

### Service Interfaces
```csharp
// Old
using GTDApp.Application.DTOs;
namespace GTDApp.Application.Interfaces;

// New
namespace GTDApp.Features.{FeatureName};
// DTOs in same namespace, no using needed
```

### Service Implementations
```csharp
// Old
using GTDApp.Application.Common.Exceptions;
using GTDApp.Application.DTOs;
using GTDApp.Application.Interfaces;
using GTDApp.Infrastructure.Persistence;
using GTDApp.Domain.Entities;
namespace GTDApp.Infrastructure.Services;

// New
using GTDApp.Shared.Exceptions;
using GTDApp.Shared.Persistence;
using GTDApp.Features.{OtherFeature}; // For cross-feature references
namespace GTDApp.Features.{FeatureName};
// DTOs, Interface, Entities in same namespace
```

### EF Core Configurations
```csharp
// Old
using GTDApp.Domain.Entities;
using GTDApp.Infrastructure.Persistence.Configurations;

// New
using GTDApp.Features.{OtherFeature}; // For relationships to other features
namespace GTDApp.Features.{FeatureName};
// Entity in same namespace
```

### Razor Pages
```razor
@* Old *@
@using GTDApp.Application.DTOs
@using GTDApp.Application.Interfaces
@using GTDApp.Domain.Enums

@* New *@
@using GTDApp.Features.{FeatureName}
@using GTDApp.Features.{OtherFeature} @* If needed for cross-feature types *@
```

## Next Steps

1. Complete Actions feature UI pages (NextActionsPage.razor, TasksPage.razor)
2. Migrate Projects feature (all files)
3. Migrate SomedayMaybe feature (all files)
4. Migrate Processing feature (all files)
5. Migrate WeeklyReview feature (all files)
6. Migrate Admin feature (all files)
7. Update DI registration in new project
8. Update DbContext to use new configurations
9. Test build and ensure all namespaces resolve correctly
