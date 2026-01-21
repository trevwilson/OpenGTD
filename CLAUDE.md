## Product Vision

This GTD app aims to be a **universal inbox** - a frictionless capture point for thoughts, tasks, and information from any source. The guiding principle: if a user thinks "I wish I could add items via X", it should already be possible.

## When to Read Other Docs

| Task | Read |
|------|------|
| Inbox capture, integrations, connectors | `docs/INBOX_VISION.md` |
| Architectural decisions, technology adoption | `docs/ARCHITECTURE_PRINCIPLES.md` |
| Writing unit tests | Use the `writing-tests` skill |

## Best Practices

### External Library Documentation

Use the Context7 MCP to check current library documentation before writing code. Training data may be outdated.

### Bead Workflow

Use beads (bd) for task tracking. Don't close a bead (used for task tracking) until after you commit the changes that complete it. This ensures user approval that the required work is actually done. Include the id of the bead being completed/worked on in the git commit message, so that it's easy to look back at closed beads for extra context about a change when needed.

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

### Secrets Management (Doppler)

Secrets (database connection strings, API keys) are managed via [Doppler](https://doppler.com). This provides centralized secrets with audit logging and environment separation.

**First-time setup:**
```bash
# Install Doppler CLI
brew install dopplerhq/cli/doppler   # macOS
# or: curl -Ls https://cli.doppler.com/install.sh | sh

# Login and link project
doppler login
doppler setup   # Select 'opengtd' project, 'dev' config
```

**Running with secrets:**
```bash
# Backend only (secrets injected from Doppler)
./scripts/dev-backend.sh

# Full stack (backend with Doppler + frontend)
./scripts/dev-full.sh

# Or manually
doppler run -- dotnet run --project src/OpenGTD
```

**Required secrets (configured in Doppler dashboard):**
| Secret | Description |
|--------|-------------|
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string |
| `Authentication__ApiKey` | API key for production auth |

**Environments:**
- `dev` - Local development (can use local DB or Neon)
- `prod` - Production deployment

## Build and Test Commands

```bash
# Build backend
dotnet build

# Run backend only (auto-applies migrations)
dotnet run --project src/OpenGTD

# Run frontend only (web)
cd frontend && pnpm run dev

# Run frontend (Electron desktop)
cd frontend && pnpm run dev:electron

# Build Electron app
cd frontend
pnpm run build:electron           # Build only
pnpm run build:win                # Build + package for Windows
pnpm run build:mac                # Build + package for macOS
pnpm run build:linux              # Build + package for Linux

# Run unit tests (~4s for 345 tests) - uses TUnit, not xUnit
dotnet test --project tests/OpenGTD.Tests

# Run integration tests (~5s for 15 tests) - requires Docker for Testcontainers
dotnet test --project tests/OpenGTD.IntegrationTests

# Run all tests
dotnet test

# Run single test class
dotnet test --project tests/OpenGTD.Tests --treenode-filter "/*/*/InboxServiceTests/*"
```

**TUnit differences from xUnit:** `[Test]` not `[Fact]`, `[Arguments]` not `[InlineData]`, `[Property]` not `[Trait]`.

**When to run tests:**
- **Unit tests** (`OpenGTD.Tests`) - Fast (~4s). Run often while developing to verify changes.
- **Integration tests** (`OpenGTD.IntegrationTests`) - Slower (~5s). Run before committing.
- **E2E tests** (`OpenGTD.E2E`) - Slowest (~35s). Run before committing.

## Pre-commit Verification

Run these checks before committing to catch CI failures early:

```bash
# Backend: build + unit tests (~8s total)
dotnet build && dotnet test tests/OpenGTD.Tests

# Frontend: lint + typecheck + tests (~5s total)
cd frontend && pnpm run lint && pnpm exec tsc --noEmit && pnpm run test:run
```

**Full CI check** (run before pushing):
```bash
# All backend tests including integration (~15s)
dotnet test

# E2E tests (~35s) - requires Docker
dotnet test tests/OpenGTD.E2E
```

## OpenAPI and TypeScript Types

The backend generates an OpenAPI spec via NSwag. The frontend generates Zod schemas from this spec, which serve as the single source of truth for both runtime validation and TypeScript types.

```bash
# With backend running (F5 or dotnet run):
cd frontend

# Export OpenAPI spec from running backend
pnpm run openapi:export

# Generate Zod schemas from spec
pnpm run openapi:generate

# Do both in one command
pnpm run openapi:sync
```

**When to regenerate:**
- After adding/modifying API endpoints
- After changing entity properties or DTOs
- After adding DataAnnotations (affects schema constraints)

**Type flow:**
```
C# Entities → OpenAPI (NSwag) → swagger.json → zod-schemas.ts → z.infer<> types
                                                      ↓
                                              types/schemas.ts (extends with frontend JOIN fields)
```

**Files:**
- `frontend/src/api/swagger.json` - OpenAPI spec (committed)
- `frontend/src/generated/zod-schemas.ts` - Generated Zod schemas (single source of truth)
- `frontend/src/types/schemas.ts` - Extends generated schemas with frontend-only fields
- `frontend/src/types/enums.ts` - Named TypeScript enums (Priority.High vs literal 3)

**Usage:**
```typescript
// Types and enums
import { ActionItemDto, Priority, ActionItemStatus } from '@/types';

// Runtime validation schemas
import { ActionItemSchema, ProjectSchema } from '@/types/schemas';
```

## Architecture Overview

**Vertical Slice Architecture (VSA)** with React frontend and .NET 10 API backend implementing GTD methodology. Uses PowerSync for offline-first sync.

### Project Structure

```
src/OpenGTD/                    # .NET Backend (API)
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
│   ├── generated/             # Auto-generated TypeScript types from OpenAPI
│   ├── hooks/                 # Shared React hooks
│   ├── lib/                   # PowerSync setup, utilities
│   └── types/                 # TypeScript types
├── electron/                  # Electron desktop app
│   ├── main.ts                # Main process (window creation, IPC)
│   ├── preload.ts             # Preload script (exposes APIs to renderer)
│   ├── tray.ts                # System tray with inbox badge
│   ├── shortcuts.ts           # Global keyboard shortcuts
│   └── window.ts              # Window state persistence
└── public/                    # Static assets, PWA icons
```

### Backend Namespace Conventions

- `OpenGTD.Features.{FeatureName}` - All feature code
- `OpenGTD.Shared` / `OpenGTD.Shared.Persistence` - Shared types
- `OpenGTD.Infrastructure` - DI registration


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

Tests mirror the feature structure in `tests/OpenGTD.Tests/Features/`.

### Quick Reference

- **Base class**: `ServiceTestBase` provides `Context`, `ContextFactory`, transaction isolation
- **Write assertions**: Use `CreateAssertContext()` for verification queries
- **Database**: Testcontainers PostgreSQL with container reuse for speed

## Technology Stack

**Backend:** .NET 10, EF Core 10, PostgreSQL, Serilog

**Frontend:** React 19, TypeScript, Vite, PowerSync, React Router, Electron (desktop), PWA (web/mobile)

**Testing:** TUnit, Moq, FluentAssertions, Testcontainers

## Error Handling

- `EntityNotFoundException` for not-found scenarios (throws from services)
- Global exception handling middleware for HTTP requests

## Logging

```csharp
_logger.LogInformation("Operation with ID: {Id}", id);
_logger.LogError(ex, "Error: {Message}", ex.Message);
```

## Production Deployment

The app is deployed across multiple platforms:

| Component | Platform | URL |
|-----------|----------|-----|
| Frontend | Cloudflare Pages | `opengtd.pages.dev` |
| Backend | Azure Container Apps | `opengtd-api-staging.*.azurecontainerapps.io` |
| Database | Neon | PostgreSQL (serverless) |
| Sync | PowerSync Cloud | Dev instance |
| Secrets | Doppler | `opengtd` project |

### Deploying Changes

Use the deploy script for all deployments:

```bash
# Deploy to staging (default)
./scripts/deploy.sh

# Deploy to production (requires tests + confirmation)
./scripts/deploy.sh --prod

# Deploy specific component
./scripts/deploy.sh backend
./scripts/deploy.sh frontend

# Preview what would be deployed
./scripts/deploy.sh --dry-run
```

**First-time Azure setup:**
```bash
./scripts/azure-setup.sh
```

**Database migrations** are auto-applied on backend startup.

### Environment Modes (Frontend)

The frontend uses Vite's `--mode` flag to select environment configuration:

| Mode | Env File | Use Case |
|------|----------|----------|
| (default) | `.env.development` | Local dev (F5), local prod builds |
| `dev` | `.env.dev` | Dev cloud deployment (Azure, PowerSync Cloud) |
| `prod` | `.env.prod` | Production deployment (future) |

**Scripts:**
- `pnpm run dev` / `pnpm run build` → default mode (localhost services)
- `pnpm run dev:cloud` → dev server against cloud services (injects secrets via Doppler)
- `pnpm run build:dev` → dev cloud build (injects secrets via Doppler)
- `pnpm run build:prod` → production build (uses Doppler `prd` config)

**Environment Variables:**

| Variable | Description |
|----------|-------------|
| `VITE_POWERSYNC_URL` | PowerSync instance URL (defaults to `localhost:8080`) |
| `VITE_API_URL` | Backend API URL (defaults to `/api`, proxied by Vite) |
| `VITE_API_KEY` | API key for backend auth |
| `VITE_POWERSYNC_JWT_SECRET` | Base64url-encoded secret for PowerSync HS256 JWT auth |
| `VITE_POWERSYNC_JWT_KID` | Key ID for JWT (must match PowerSync config) |

**Secrets:** URLs are in `.env.dev` (committed). Secrets come from:
- **Local cloud builds:** Doppler (automatically injected by scripts)
- **Cloudflare Pages:** Set in dashboard

### Checking Logs

```bash
# Azure Container Apps backend logs
az containerapp logs show -n opengtd-api-staging -g opengtd-rg --follow

# Deployment history
tail -20 .deploy-log

# Cloudflare Pages logs (via dashboard)
# https://dash.cloudflare.com → Pages → opengtd → Deployments
```

### Notes

- Free tiers have cold starts (~3-5s after inactivity)
- PowerSync uses HS256 JWT authentication (secret must be configured in both frontend env and PowerSync Cloud dashboard)
- Command timeout is 120s for cloud DB cold starts

## What NOT to Do

- **Don't implement repository pattern** - DbContext already provides it
- **Don't put truly shared code in features** - Only Priority and BaseEntity go in Shared
