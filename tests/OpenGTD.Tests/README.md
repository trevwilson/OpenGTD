# OpenGTD.Tests

Test project for the GTD Application.

## Test Frameworks

- **xUnit** - Testing framework
- **Moq** - Mocking framework for dependencies
- **FluentAssertions** - Fluent assertion library for readable tests
- **Coverlet** - Code coverage collection

## Running Tests

```bash
# Run all tests
dotnet test

# Run with coverage
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover

# Run specific test class
dotnet test --filter FullyQualifiedName~TestClassName
```

## Project Structure

- **Unit/** - Unit tests for individual components
  - **Services/** - Tests for service classes (with mocked dependencies)
  - **Extensions/** - Tests for extension methods
- **Integration/** - Integration tests that test multiple components together
- **Helpers/** - Test helpers, builders, and utilities

## Best Practices

1. **Naming Convention**: `ClassName_MethodName_Scenario_ExpectedBehavior`
2. **Arrange-Act-Assert**: Structure tests clearly
3. **One Assertion Per Test**: Keep tests focused
4. **Use Test Builders**: Use `TestDataBuilder` for creating test data
5. **Mock External Dependencies**: Use Moq for database, external services, etc.
6. **Fast Tests**: Unit tests should run quickly (< 100ms each)

