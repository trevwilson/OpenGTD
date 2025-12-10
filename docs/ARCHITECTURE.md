# Architecture and Best Practices

This document summarizes the architectural decisions and best practices followed in the GTD App codebase. It is intended to help future developers (including AI agents) understand the project's structure and conventions.

## Table of Contents

1. [Architecture Overview](#architecture-overview)
2. [Key Architectural Decisions](#key-architectural-decisions)
3. [Best Practices We Follow](#best-practices-we-follow)
4. [Technology Stack](#technology-stack)
5. [Project Structure](#project-structure)
6. [Important Patterns](#important-patterns)
7. [What NOT to Do](#what-not-to-do)

---

## Architecture Overview

This application follows **Clean Architecture** principles with a 4-layer structure:

1. **Domain Layer** (`GTDApp.Domain`) - Core business entities and enums
2. **Application Layer** (`GTDApp.Application`) - Business logic interfaces, DTOs, and exceptions
3. **Infrastructure Layer** (`GTDApp.Infrastructure`) - Data access, EF Core, service implementations
4. **Web Layer** (`GTDApp.Web`) - Blazor Server UI, middleware, configuration

### Dependency Flow

```
Web → Application → Domain
  ↓         ↓
Infrastructure → Domain
```

- **Domain** has no dependencies
- **Application** depends only on **Domain**
- **Infrastructure** depends on **Application** and **Domain**
- **Web** depends on **Application**, **Infrastructure**, and **Domain**

---

## Key Architectural Decisions

### 1. **DbContextFactory Pattern for Blazor Server** ✅

**Decision:** Use `IDbContextFactory<GTDDbContext>` instead of injecting `DbContext` directly.

**Why:**
- Blazor Server uses SignalR connections that persist across multiple HTTP requests
- Scoped services live for the entire circuit lifetime, not per-request
- DbContext is not thread-safe and should be short-lived
- Microsoft explicitly recommends this pattern for Blazor Server apps

**Implementation:**
- All services inject `IDbContextFactory<GTDDbContext>`
- Each method creates a new context using `using var context = _contextFactory.CreateDbContext()`
- Contexts are automatically disposed at the end of each operation

**Reference:** [ASP.NET Core Blazor with Entity Framework Core](https://learn.microsoft.com/en-us/aspnet/core/blazor/blazor-ef-core)

### 2. **No Repository Pattern** ✅

**Decision:** Do NOT implement a full repository pattern.

**Why:**
- `DbContext` already implements Repository + Unit of Work patterns
- Repository pattern is primarily useful for:
  - Testing scenarios (we use in-memory databases instead)
  - Swapping data access technologies (not needed)
  - Abstracting complex queries (our service layer handles this)
- Adding repositories would add unnecessary abstraction without clear benefit

**Reference:** [DbContext Class Definition](https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.dbcontext?view=efcore-10.0) - "DbContext is a combination of the Unit Of Work and Repository patterns"

### 3. **Service Layer Pattern** ✅

**Decision:** Use a service layer to encapsulate business logic and data access.

**Why:**
- Provides clear separation of concerns
- Makes business logic testable
- Allows for future extension (e.g., caching, validation)
- Follows Clean Architecture principles

**Implementation:**
- Services are in `GTDApp.Infrastructure.Services`
- Interfaces are in `GTDApp.Application.Interfaces`
- Services are registered as scoped in DI container

### 4. **Sealed DbContext** ✅

**Decision:** `GTDDbContext` is sealed.

**Why:**
- Microsoft recommends sealing classes not intended for inheritance
- Prevents accidental inheritance
- Improves performance (minor optimization)

**Reference:** [DbContext Lifetime, Configuration, and Initialization](https://learn.microsoft.com/en-us/ef/core/dbcontext-configuration/#dbcontextoptions)

---

## Best Practices We Follow

### 1. **Async/Await Patterns**

- ✅ All async methods are properly awaited
- ✅ No fire-and-forget patterns (`_ = Method()`)
- ✅ All database operations use async methods (`ToListAsync()`, `SaveChangesAsync()`, etc.)

### 2. **Error Handling**

- ✅ Global exception handling middleware for HTTP requests
- ✅ Custom `EntityNotFoundException` for not-found scenarios
- ✅ `ErrorBoundary` components for Blazor UI errors
- ✅ Proper error logging with context

### 3. **Logging**

- ✅ Structured logging with Serilog
- ✅ Appropriate log levels (Information, Warning, Error)
- ✅ Contextual information in log messages
- ✅ Console and file sinks configured

### 4. **Dependency Injection**

- ✅ Constructor injection for all dependencies
- ✅ Services registered as scoped (appropriate for Blazor Server)
- ✅ Interfaces for all services (enables testing and flexibility)
- ✅ No service locator pattern

### 5. **Entity Framework Core**

- ✅ Use `IDbContextFactory` for Blazor Server
- ✅ Short-lived contexts (one per operation)
- ✅ Proper disposal of contexts
- ✅ Audit fields (CreatedAt, ModifiedAt) handled automatically
- ✅ Entity configurations in separate files

### 6. **Code Organization**

- ✅ Clean Architecture layers
- ✅ DTOs for data transfer
- ✅ Domain entities separate from DTOs
- ✅ Configuration classes for EF Core entities
- ✅ Extension methods for DI registration

---

## Technology Stack

- **.NET 10.0** - Latest framework version
- **Blazor Server** - Interactive server-side rendering
- **Entity Framework Core 10.0** - ORM
- **SQLite** - Database (can be switched to SQL Server)
- **Serilog** - Structured logging
- **xUnit** - Testing framework
- **Moq** - Mocking framework
- **FluentAssertions** - Test assertions

---

## Project Structure

```
GTDApp/
├── src/
│   ├── GTDApp.Domain/              # Domain entities and enums
│   ├── GTDApp.Application/         # Interfaces, DTOs, exceptions
│   ├── GTDApp.Infrastructure/      # Services, EF Core, persistence
│   └── GTDApp.Web/                 # Blazor UI, middleware, startup
├── tests/
│   └── GTDApp.Tests/               # Unit tests
└── docs/                           # Documentation
```

### Key Directories

- **Domain/Entities/** - Core business entities
- **Domain/Enums/** - Domain enumerations
- **Application/DTOs/** - Data transfer objects
- **Application/Interfaces/** - Service interfaces
- **Application/Common/Exceptions/** - Custom exceptions
- **Infrastructure/Services/** - Service implementations
- **Infrastructure/Persistence/** - DbContext and configurations
- **Web/Components/** - Blazor components
- **Web/Middleware/** - HTTP middleware

---

## Important Patterns

### Service Pattern

```csharp
public class MyService : IMyService
{
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly ILogger<MyService> _logger;

    public MyService(
        IDbContextFactory<GTDDbContext> contextFactory,
        ILogger<MyService> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    public async Task<ResultDto> DoSomethingAsync()
    {
        using var context = _contextFactory.CreateDbContext();
        // ... operations using context
        await context.SaveChangesAsync();
        return result;
    }
}
```

### Error Handling Pattern

```csharp
// In services
if (entity == null)
{
    throw new EntityNotFoundException("EntityName", id);
}

// In middleware
catch (EntityNotFoundException ex)
{
    response.StatusCode = (int)HttpStatusCode.NotFound;
    errorResponse.Message = ex.Message;
}
```

### Logging Pattern

```csharp
_logger.LogInformation("Operation started with ID: {Id}", id);
_logger.LogWarning("Warning message: {Message}", message);
_logger.LogError(ex, "Error occurred: {Message}", ex.Message);
```

---

## What NOT to Do

### ❌ Don't Use Repository Pattern
- DbContext already provides this functionality
- Adds unnecessary abstraction

### ❌ Don't Inject DbContext Directly in Blazor Server
- Use `IDbContextFactory` instead
- Prevents threading and memory issues

### ❌ Don't Use Fire-and-Forget Async
- Always await async methods
- Prevents silent failures

### ❌ Don't Use Service Locator Pattern
- Use constructor injection instead
- Better testability and clarity

### ❌ Don't Create Long-Lived DbContext Instances
- Create one per operation
- Dispose properly

---

## Future Considerations

### Validation
- FluentValidation will be added once the full data model is complete
- Currently deferred to avoid premature abstraction

### Caching
- Consider adding caching for frequently accessed data
- Use `IMemoryCache` or `IDistributedCache`

### Background Services
- For long-running operations, use `IHostedService`
- Create new scopes for background work

---

## References

- [ASP.NET Core Blazor with Entity Framework Core](https://learn.microsoft.com/en-us/aspnet/core/blazor/blazor-ef-core)
- [DbContext Lifetime, Configuration, and Initialization](https://learn.microsoft.com/en-us/ef/core/dbcontext-configuration/)
- [Common web application architectures](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures)
- [Dependency injection in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/dependency-injection)
- [ASP.NET Core Best Practices](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/best-practices)

