// Enable parallel test execution at class level - tests within a class share a fixture
// but different classes run in parallel. Reduces server startup overhead from 39 to 6.
[assembly: Parallelize(Workers = 6, Scope = ExecutionScope.ClassLevel)]
