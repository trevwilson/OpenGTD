# Integration Tests

This folder contains integration tests that test multiple components working together.

## Structure

- **Services/** - Integration tests for services with database
- **API/** - Integration tests for API endpoints (if applicable)

## Best Practices

- Use a test database (in-memory SQLite or separate test database)
- Clean up test data after each test
- Test real workflows end-to-end
- Use TestContainers for database testing if needed

