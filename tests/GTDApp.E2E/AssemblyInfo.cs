// Enable parallel test execution - each test gets its own WebApplication and database
// Limit to 12 workers to balance parallelism with resource contention
[assembly: Parallelize(Workers = 12, Scope = ExecutionScope.MethodLevel)]
