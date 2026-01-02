// Enable parallel test execution - each test gets its own WebApplication and database
[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)]
