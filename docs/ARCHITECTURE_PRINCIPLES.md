# Architecture Decision Principles

This document captures the factors that influence architectural decisions for this project. Reference this when evaluating significant technical choices like framework adoption, structural refactors, or technology migrations.

## Project Context

This is a **personal GTD application** - not a product aimed at mass adoption. However, it also serves as a **learning platform** for exploring technologies and patterns. Both of these roles are valid and intentional.

## Decision-Making Framework

When evaluating architectural options, weigh these factors:

### 1. Learning Value is Legitimate

Choosing a technology because it's interesting or builds employable skills is valid, even if a simpler solution would suffice. This is a personal project - exploring and learning are part of the point.

**However**: Be honest about when you're choosing something for learning vs. because it's the right tool. Document which it is so future decisions have context.

### 2. Battle-Tested Over Roll-Your-Own

For problems with significant depth (state management, authentication, caching, etc.), prefer established libraries over custom implementations. The rabbit holes are deeper than they appear, and the learning value often comes from *using* well-designed systems, not reinventing them.

**Signs a problem has "significant depth":**
- Multiple popular libraries exist to solve it
- The simple solution keeps growing edge cases
- You find yourself saying "we just need to handle one more thing"

### 3. Address Root Causes, Not Symptoms

Before adopting a solution, verify it solves the actual problem. Example from this project: UI components not staying in sync felt like a "Blazor Server vs WebAssembly" issue, but was actually a state management pattern issue. Switching hosting models wouldn't have fixed it.

**Ask**: "If we adopt X, what specific problem does it solve? Would a different approach solve the same problem more directly?"

### 4. Transferable Skills Over Framework-Specific Patterns

When choosing between approaches that require similar effort, prefer ones that teach broadly applicable concepts:
- Redux/Flux patterns (used across React, Vue, Angular, Blazor) over Blazor-specific cascading state
- SQL and relational modeling over ORM-specific patterns
- HTTP/REST conventions over framework-specific abstractions

### 5. Complexity Budget is Real

Every architectural choice has a complexity cost. The budget isn't unlimited, even for learning purposes. A project with too many "interesting" choices becomes hard to work with.

**Guideline**: One or two "learning experiments" at a time is sustainable. More than that fragments focus and makes the codebase harder to reason about.

### 6. Pragmatism Over Purity

"Best practice" and "correct architecture" matter less than a working system you enjoy using. If something works and you understand it, that's often good enough.

**Corollary**: Don't let perfect be the enemy of good, but also don't use "pragmatism" to avoid learning better approaches.

## Current Architectural Decisions

Document significant decisions here for context:

### React + .NET API (migrated from Blazor Server)
**Decision**: Migrate from Blazor Server to React frontend with .NET API backend
**Reasoning**:
- PowerSync for offline-first sync requires a JavaScript runtime (IndexedDB, Web Workers)
- React ecosystem is more mature for complex UI patterns (drag-drop, virtualization)
- TypeScript provides better tooling and type safety for frontend code
- Skills are more transferable across the industry
- Vite provides excellent developer experience with instant HMR

**Trade-off**: Now requires maintaining two codebases and an API layer, but the benefits outweigh the complexity for this use case.

### PowerSync for Offline-First Sync
**Decision**: Use PowerSync for real-time sync with offline support
**Reasoning**:
- Handles complex sync scenarios (conflicts, partial sync, reconnection)
- Works with PostgreSQL backend
- Provides reactive queries in the frontend
- Battle-tested solution vs. rolling our own sync logic

### Vertical Slice Architecture
**Decision**: Feature folders over traditional layered architecture
**Reasoning**: Keeps related code together, makes features self-contained, reduces the need to jump between folders. Applied to both backend (Features/) and frontend (features/).

## When to Reference This Document

- Before adopting a new library or framework
- When considering a significant refactor
- When debating between multiple valid approaches
- During architectural discussions or planning sessions

## Anti-Patterns to Avoid

1. **Resume-Driven Development**: Choosing tech purely because it looks good on a resume, without genuine interest or applicability
2. **Premature Abstraction**: Building infrastructure for problems you don't have yet
3. **Analysis Paralysis**: Spending more time evaluating options than it would take to try one
4. **Sunk Cost Loyalty**: Keeping a bad decision because of time already invested
5. **Complexity Denial**: Pretending an "interesting" choice isn't adding real complexity
