# GTD App

A personal Getting Things Done (GTD) application built with .NET 10, React 19, and Entity Framework Core. Uses PowerSync for offline-first real-time synchronization.

## Documentation

- **[Architecture Principles](docs/ARCHITECTURE_PRINCIPLES.md)** - Architectural decision-making framework and principles
- **[Inbox Vision](docs/INBOX_VISION.md)** - Universal inbox philosophy and integration goals
- **[Testing Guidelines](docs/TESTING.md)** - Testing best practices, especially for the IDbContextFactory pattern
- **[Quick Reference](CLAUDE.md)** - Development workflow, commands, and patterns

## Quick Start

1. Build the solution: `dotnet build`
2. Run migrations: The app automatically applies migrations on startup
3. Run the app: Press **F5** in VS Code to start both backend and frontend with hot reload
   - Backend API: `http://localhost:5272` (or HTTPS on 7027)
   - Frontend dev server: `http://localhost:3000`
   - Frontend proxies `/api` requests to the backend

## Project Structure

- `src/GTDApp/` - .NET 10 Backend (API)
  - `Features/` - Feature folders using Vertical Slice Architecture (each slice self-contained)
  - `Shared/` - BaseEntity, Priority, Exceptions, Persistence
  - `Infrastructure/` - DI setup, migrations
  - `Web/` - Program.cs, API endpoints, Middleware
- `frontend/` - React 19 Frontend
  - `src/components/` - Shared UI components
  - `src/features/` - Feature-specific components and hooks
  - `src/lib/powersync/` - PowerSync setup for offline-first sync
- `tests/GTDApp.Tests/` - Unit tests (TUnit, Testcontainers PostgreSQL)

See [CLAUDE.md](CLAUDE.md) for detailed architecture documentation and development workflow.

