# Testing Workflow - REQUIRED FOR ALL NEW FEATURES

## ⚠️ CRITICAL: Tests are MANDATORY for all new service methods and business logic

## Workflow Checklist

When implementing ANY new feature, you MUST:

1. ✅ **Before coding**: Identify what needs testing
   - New service methods → Unit tests required
   - Business logic changes → Unit tests required
   - Complex workflows → Integration tests considered

2. ✅ **During implementation**: Write tests alongside code
   - Don't wait until the end
   - Write tests as you implement each method
   - Use TDD when possible (write test first, then implement)

3. ✅ **Before committing**: Verify tests pass
   - Run `dotnet test` to ensure all tests pass
   - Ensure new tests follow existing patterns (AAA, fresh context for assertions)
   - Check test coverage for new code

4. ✅ **In commit message**: Mention tests
   - Example: "Add dependency management with tests"
   - Makes it clear tests were included

## Test Coverage Requirements

### Service Methods - ALL must have tests:
- ✅ Create methods → Test successful creation, validation, error cases
- ✅ Update methods → Test successful update, not found, validation
- ✅ Delete methods → Test successful deletion, not found
- ✅ Get methods → Test filtering, ordering, edge cases
- ✅ Complex business logic → Test all branches and edge cases

### What to Test:
- ✅ Happy path (successful operation)
- ✅ Error cases (not found, validation errors)
- ✅ Edge cases (empty collections, null values, boundary conditions)
- ✅ Business rules (prerequisites, dependencies, status transitions)

### What NOT to Test:
- ❌ Simple property getters/setters
- ❌ DTOs (unless they have business logic)
- ❌ Framework code (EF Core, Blazor)

## Test Patterns (from TESTING.md)

### For Write Operations (Create, Update, Delete):
```csharp
// Use fresh context for assertions (matches production behavior)
using var assertContext = _contextFactory.CreateDbContext();
var result = await assertContext.Entities.FindAsync(id);
result.Should().NotBeNull();
```

### For Read Operations:
```csharp
// Can use test context directly
var result = await _service.GetAllAsync();
result.Should().HaveCount(expectedCount);
```

## Examples of Missing Tests (to avoid):

❌ **ActionService.CreateAsync** - No tests yet
❌ **ActionService dependency methods** - No tests yet
   - AddDependencyAsync
   - RemoveDependencyAsync
   - DetectCircularDependencyAsync
❌ **ProjectService methods** - Some tests exist, but not all

## How to Remember

1. **Always check existing test files** before implementing
2. **Create test file** if it doesn't exist
3. **Add test methods** for each new service method
4. **Run tests** before considering feature complete
5. **Update project overview** to reflect new test coverage

## Red Flags (Stop and Add Tests)

If you see any of these, STOP and add tests:
- New service method with no corresponding test
- Complex business logic without tests
- Validation logic without tests
- Error handling without tests

