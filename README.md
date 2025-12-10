# GTD App

A personal Getting Things Done (GTD) application built with .NET 10, Blazor Server, and Entity Framework Core.

## Documentation

- **[Architecture and Best Practices](docs/ARCHITECTURE.md)** - Comprehensive guide to the codebase architecture, patterns, and conventions
- **[Testing Guidelines](docs/TESTING.md)** - Testing best practices, especially for the IDbContextFactory pattern

## Quick Start

1. Build the solution: `dotnet build`
2. Run migrations: The app automatically applies migrations on startup
3. Run the app: Press F5 or `dotnet run --project src/GTDApp.Web`

## Project Structure

- `src/GTDApp.Domain` - Core business entities and enums
- `src/GTDApp.Application` - Business logic interfaces, DTOs, exceptions
- `src/GTDApp.Infrastructure` - Data access, EF Core, service implementations
- `src/GTDApp.Web` - Blazor Server UI, middleware, configuration
- `tests/GTDApp.Tests` - Unit tests

See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for detailed architecture documentation.

