using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GTDApp.E2E;

/// <summary>
/// Assembly-level test setup for starting/stopping the GTD application.
/// </summary>
[TestClass]
public static class TestSetup
{
    private static GtdAppFixture? _fixture;

    /// <summary>
    /// The base URL of the running test application.
    /// </summary>
    public static string BaseUrl => _fixture?.BaseUrl ?? throw new InvalidOperationException("Fixture not started");

    [AssemblyInitialize]
    public static async Task AssemblyInitialize(TestContext context)
    {
        _fixture = new GtdAppFixture();
        await _fixture.StartAsync();
    }

    [AssemblyCleanup]
    public static async Task AssemblyCleanup()
    {
        if (_fixture != null)
        {
            await _fixture.DisposeAsync();
            _fixture = null;
        }
    }
}
