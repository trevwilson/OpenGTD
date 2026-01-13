---
name: writing-tests
description: Use when writing unit tests or component tests for the GTD app. Covers TUnit, bUnit, Moq patterns, and project-specific testing conventions.
---

# Writing Tests for OpenGTD

This skill covers testing patterns specific to this .NET 10 Blazor Server application using TUnit, bUnit, Moq, and FluentAssertions.

## Test Framework: TUnit (not xUnit)

TUnit provides ~3x faster test execution. Key differences from xUnit:

```csharp
// TUnit uses [Test] not [Fact]
[Test]
public void MyTest() { }

// Parameterized tests use [Arguments] not [InlineData]
[Test]
[Arguments("value1", 1)]
[Arguments("value2", 2)]
public void ParameterizedTest(string str, int num) { }

// [Property] instead of [Trait] for categorization
[Test]
[Property("Category", "Integration")]
public void CategorizedTest() { }
```

### Running Tests

```bash
# All tests
dotnet test --project tests/OpenGTD.Tests

# Single test class (TUnit filter syntax)
dotnet test --project tests/OpenGTD.Tests -- --treenode-filter "/*/*/MyServiceTests/*"

# Single test method
dotnet test --project tests/OpenGTD.Tests -- --treenode-filter "/*/*/MyServiceTests/MyTest"
```

## Service Tests

### Setup Pattern

Services use `IDbContextFactory<GTDDbContext>` - always use this pattern:

```csharp
public class MyServiceTests : IDisposable
{
    private readonly string _databaseName;
    private readonly GTDDbContext _context;
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly MyService _service;

    public MyServiceTests()
    {
        _databaseName = Guid.NewGuid().ToString();
        _context = TestDbContextFactory.CreateInMemoryContext(_databaseName);
        _contextFactory = TestDbContextFactory.CreateFactory(_context, _databaseName);
        _service = new MyService(_contextFactory, Mock.Of<ILogger<MyService>>());
    }

    public void Dispose() => _context.Dispose();
}
```

### Write Operation Assertions

Always use a **fresh context** to verify database state after writes:

```csharp
// Act
await _service.DeleteAsync(id);

// Assert - fresh context to verify
using var assertContext = _contextFactory.CreateDbContext();
var result = await assertContext.Entities.FindAsync(id);
result.Should().BeNull();
```

## Component Tests (bUnit)

### Base Class

All component tests extend `ComponentTestBase` which provides:
- Pre-configured service mocks (`MockInboxService`, `MockActionService`, etc.)
- JSInterop setup in loose mode
- Helper methods (`CreateInboxItem`, `CreateContext`, `CreateProject`, `CreateAction`)

```csharp
public class MyPageTests : ComponentTestBase
{
    [Test]
    public void MyPage_ShowsContent()
    {
        // Mocks are already available
        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(new List<InboxItemDto>());

        var cut = Render<MyPage>();
        cut.WaitForState(() => cut.Markup.Contains("Expected content"));

        cut.Markup.Should().Contain("Expected content");
    }
}
```

### Critical: WaitForState

Always use `WaitForState()` after rendering async components:

```csharp
var cut = Render<MyPage>();
// DON'T assert immediately - async load hasn't completed
cut.WaitForState(() => cut.Markup.Contains("Loaded content"));
// NOW assert
cut.Markup.Should().Contain("Loaded content");
```

### Input Events: oninput vs onchange

Components may use different event handlers. Check the error message if your test fails:

```csharp
// For immediate/oninput binding (most IR components)
await input.InputAsync(new ChangeEventArgs { Value = "text" });

// For onchange binding (standard HTML inputs)
await input.ChangeAsync(new ChangeEventArgs { Value = "text" });

// Error tells you which events are available:
// "does not have 'onchange'. It does have 'oninput', 'onfocus', 'onblur'"
```

### CSS Selectors

bUnit supports `:contains()` pseudo-selector (non-standard but useful):

```csharp
cut.Find("button:contains('Save')");
cut.Find(".ir-card:contains('My Title')");
```

### Testing Callbacks

```csharp
var clicked = false;
var cut = Render<MyComponent>(p => p
    .Add(x => x.OnClick, EventCallback.Factory.Create(this, () => clicked = true)));

await cut.Find("button").ClickAsync(new MouseEventArgs());
clicked.Should().BeTrue();
```

### Two-Way Binding Gotcha

Clicking buttons inside nested components (like IrModal) may not trigger `ShowChanged` reliably. Test button presence instead:

```csharp
// Instead of testing callback fired:
var cancelButton = cut.Find("button:contains('Cancel')");
cancelButton.Should().NotBeNull();
cancelButton.HasAttribute("disabled").Should().BeFalse();
```

## Mocking Patterns

### Return Types Must Match Interface

```csharp
// If interface returns Task<ActionItemDto>:
MockActionService
    .Setup(x => x.UpdateAsync(1, It.IsAny<ActionItemDto>()))
    .ReturnsAsync(action);  // NOT Returns(Task.CompletedTask)

// If interface returns Task:
MockInboxService
    .Setup(x => x.DeleteAsync(1))
    .Returns(Task.CompletedTask);  // NOT ReturnsAsync()
```

### SetupSequence for Multiple Calls

```csharp
MockInboxService
    .SetupSequence(x => x.GetUnprocessedItemsAsync())
    .ReturnsAsync(initialItems)   // First call
    .ReturnsAsync(updatedItems);  // Second call (after OnChange)
```

### Verification with Base Setup

`ComponentTestBase` may call services during setup. Use `Times.AtLeastOnce`:

```csharp
MockContextService.Verify(x => x.GetActiveContextsAsync(), Times.AtLeastOnce);
```

### Validation Errors

```csharp
var failures = new List<FluentValidation.Results.ValidationFailure>
{
    new("Title", "Title is required")
};
MockActionService
    .Setup(x => x.UpdateAsync(1, It.IsAny<ActionItemDto>()))
    .ThrowsAsync(new FluentValidation.ValidationException(failures));
```

## Testing OnChange Events

Use `CaptureInboxOnChange()` and `InvokeInboxServiceOnChangeAsync()`:

```csharp
[Test]
public async Task Page_OnChange_ReloadsData()
{
    CaptureInboxOnChange();  // Before render

    MockInboxService
        .SetupSequence(x => x.GetItemsAsync())
        .ReturnsAsync(initialItems)
        .ReturnsAsync(updatedItems);

    var cut = Render<MyPage>();
    cut.WaitForState(() => cut.Markup.Contains("Initial"));

    await InvokeInboxServiceOnChangeAsync();  // Trigger reload

    cut.WaitForState(() => cut.Markup.Contains("Updated"));
}
```

## What NOT to Test in bUnit

- `PageTitle` component (doesn't render `<title>` element)
- Complex JS interop (use E2E tests instead)
- Keyboard shortcuts that require JS handlers

## Nullability in Generic Components

When testing generic components, type parameters must match:

```csharp
// ❌ FAILS - mismatched nullability
Render<IrInlineSelect<Priority>>(p => p
    .Add(x => x.ValueChanged, EventCallback.Factory.Create<Priority?>(this, v => {})));

// ✅ WORKS - both non-nullable
Render<IrInlineSelect<Priority>>(p => p
    .Add(x => x.ValueChanged, EventCallback.Factory.Create<Priority>(this, v => {})));
```

## Test File Locations

```
tests/OpenGTD.Tests/
├── Features/           # Service tests mirror src structure
│   ├── Actions/ActionServiceTests.cs
│   ├── Inbox/InboxServiceTests.cs
│   └── ...
├── Components/         # All bUnit component tests
│   ├── ComponentTestBase.cs
│   ├── ProcessPageTests.cs
│   ├── IrButtonTests.cs
│   └── ...
├── Shared/             # Shared utility tests
└── Helpers/            # Test utilities
```
