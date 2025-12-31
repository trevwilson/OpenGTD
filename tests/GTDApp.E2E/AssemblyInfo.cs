using Microsoft.VisualStudio.TestTools.UnitTesting;

// Enable parallel test execution - PageTest provides browser context isolation per test
[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)]
