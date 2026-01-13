# Code Style and Conventions

## Language and Framework
- **Language**: C# 12
- **Framework**: .NET 8.0 Blazor Web App (Interactive Server)
- **Nullable Reference Types**: Enabled
- **Implicit Usings**: Enabled
- **Database**: SQLite via Entity Framework Core 8.x

## Architecture
- **Pattern**: Clean Architecture with 4 layers
  - `OpenGTD.Domain` - Entities, Enums, core interfaces
  - `OpenGTD.Application` - Services, DTOs, business logic
  - `OpenGTD.Infrastructure` - EF Core DbContext, repositories, migrations
  - `OpenGTD.Web` - Blazor components, pages, UI

## Data Layer Abstraction
- Repository pattern with interfaces in Application layer
- Implementations in Infrastructure layer
- SQLite-specific code should be commented with `// MIGRATION NOTE:` for future database swaps

## Entity Naming
- Use `ActionItem` instead of `Task` to avoid conflict with `System.Threading.Task`

## Blazor Conventions
- Use `@rendermode InteractiveServer` for interactive components
- Feature-based folder organization under `Components/Features/`
- Shared components under `Components/Shared/`