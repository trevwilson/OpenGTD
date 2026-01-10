## Project Status

The project is currently undergoing a migration from a Blazor server setup to .NET Minimal APIs with a React frontend. As long as you are on the react-rewrite branch this migration isn't complete, and tasks related to implementing functionality that existed in the Blazor should query code on the master branch (which is also checked out in a git worktree) to see the existing implementation and reuse it as much as possible rather than creating one from scratch.

## Product Vision

This GTD app aims to be a **universal inbox** - a frictionless capture point for thoughts, tasks, and information from any source. The guiding principle: if a user thinks "I wish I could add items via X", it should already be possible.

## When to Read Other Docs

| Task | Read |
|------|------|
| Inbox capture, integrations, connectors | `docs/INBOX_VISION.md` |
| Architectural decisions, technology adoption | `docs/ARCHITECTURE_PRINCIPLES.md` |
| Writing unit tests | Use the `writing-tests` skill |
| IDbContextFactory testing patterns | `docs/TESTING.md` |

## Best Practices

### External Library Documentation

Use the Context7 MCP to check current library documentation before writing code. Training data may be outdated.

### Bead Workflow

Use beads (bd) for task tracking. Don't close a bead (used for task tracking) until after you commit the changes that complete it. This ensures user approval that the required work is actually done.

### "Owner vs Consumer" Principle

When deciding where code lives, identify the owner (the authority that produces, manages, or is the source of truth) versus consumers. Code always lives with its owner. Consumers import/reference/subscribe to it.

### LSP Usage

Prefer LSP tools over searching/grepping or reading large chunks of files when they offer the functionality you need.

### Local Development

Press **F5** in VS Code to start the full stack:
- Backend API on `http://localhost:5272` (or HTTPS on 7027)
- Frontend dev server on `http://localhost:3000`
- Chrome with debug port 9222 for MCP devtools

Backend and frontend terminals appear side-by-side. The frontend proxies `/api` requests to the backend.

## Build and Test Commands

```bash
# Build backend
dotnet build

# Run backend only (auto-applies migrations)
dotnet run --project src/GTDApp

# Run frontend only
cd frontend && npm run dev

# Run unit tests (~3.5s for 345 tests) - uses TUnit, not xUnit
dotnet test --project tests/GTDApp.Tests

# Run integration tests (~5s for 15 tests) - requires Docker for Testcontainers
dotnet test --project tests/GTDApp.IntegrationTests

# Run all tests
dotnet test

# Run single test class
dotnet test --project tests/GTDApp.Tests --treenode-filter "/*/*/InboxServiceTests/*"
```

**TUnit differences from xUnit:** `[Test]` not `[Fact]`, `[Arguments]` not `[InlineData]`, `[Property]` not `[Trait]`.

## Architecture Overview

**Vertical Slice Architecture (VSA)** with React frontend and .NET 10 API backend implementing GTD methodology. Uses PowerSync for offline-first sync.

### Project Structure

```
src/GTDApp/                    # .NET Backend (API)
├── Features/                  # Feature folders (each slice self-contained)
│   ├── Actions/               # Entity, DTOs, Service, Configuration
│   ├── Contexts/              # (same pattern for all features)
│   ├── Inbox/
│   ├── Processing/
│   ├── Projects/
│   ├── Reference/
│   ├── SomedayMaybe/
│   ├── WeeklyReview/
│   └── Attachments/
├── Shared/                    # BaseEntity, Priority, Exceptions, Persistence
├── Infrastructure/            # DI setup, migrations
└── Web/                       # Program.cs, API endpoints, Middleware

frontend/                      # React Frontend
├── src/
│   ├── components/            # Shared UI components
│   ├── features/              # Feature-specific components and hooks
│   ├── hooks/                 # Shared React hooks
│   ├── lib/                   # PowerSync setup, utilities
│   └── types/                 # TypeScript types
└── public/                    # Static assets, PWA icons
```

### Backend Namespace Conventions

- `GTDApp.Features.{FeatureName}` - All feature code
- `GTDApp.Shared` / `GTDApp.Shared.Persistence` - Shared types
- `GTDApp.Infrastructure` - DI registration

### Critical Pattern: IDbContextFactory

**All services must use `IDbContextFactory<GTDDbContext>`**, not direct DbContext injection. This ensures proper connection management and enables transaction-based test isolation.

```csharp
public class MyService : IMyService
{
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;

    public async Task DoSomethingAsync()
    {
        using var context = _contextFactory.CreateDbContext();
        // ... operations
        await context.SaveChangesAsync();
    }
}
```

### Service Pattern

- Interface and implementation in same feature folder
- Services registered as scoped in `Infrastructure/DependencyInjection.cs`
- **No repository pattern** - DbContext already implements Repository + Unit of Work
- Features can reference other features

### API Endpoints

API endpoints are defined in `Web/ApiEndpoints.cs` using minimal APIs. The frontend communicates via `/api/*` routes which are proxied by Vite in development.

### GTD Processing Flow

```
InboxItem → Process → ActionItem | Project | SomedayMaybeItem | ReferenceItem | Delete
```

## Testing

**All new service methods MUST have unit tests.** Use the `writing-tests` skill for detailed patterns.

Tests use Testcontainers PostgreSQL for production parity. Each test runs in a transaction that gets rolled back for isolation.

### Test Structure

Tests mirror the feature structure in `tests/GTDApp.Tests/Features/`.

### Quick Reference

- **Base class**: `ServiceTestBase` provides `Context`, `ContextFactory`, transaction isolation
- **Write assertions**: Use `CreateAssertContext()` for verification queries
- **Database**: Testcontainers PostgreSQL with container reuse for speed

## Technology Stack

**Backend:** .NET 10, EF Core 10, PostgreSQL, Serilog

**Frontend:** React 19, TypeScript, Vite, Tailwind CSS, PowerSync, React Router, TanStack Query

**Testing:** TUnit, Moq, FluentAssertions, Testcontainers

## Error Handling

- `EntityNotFoundException` for not-found scenarios (throws from services)
- Global exception handling middleware for HTTP requests

## Logging

```csharp
_logger.LogInformation("Operation with ID: {Id}", id);
_logger.LogError(ex, "Error: {Message}", ex.Message);
```

## What NOT to Do

- **Don't inject DbContext directly** - Use IDbContextFactory
- **Don't implement repository pattern** - DbContext already provides it
- **Don't create long-lived DbContext instances** - One per operation
- **Don't put truly shared code in features** - Only Priority and BaseEntity go in Shared
