using Microsoft.Playwright;
using Microsoft.Playwright.MSTest;

namespace OpenGTD.E2E;

/// <summary>
/// Base class for E2E tests that automatically captures traces on test failure.
/// Traces are saved to playwright-traces/ directory and can be viewed with:
///   npx playwright show-trace path/to/trace.zip
/// </summary>
public abstract class TracingPageTest : PageTest
{
    /// <summary>
    /// Set to true to enable tracing during test runs. Adds overhead but captures
    /// detailed traces on failure for debugging. Default: true for debugging.
    /// </summary>
    protected static bool EnableTracing { get; set; } = false;

    /// <summary>
    /// Directory where traces are saved on failure.
    /// </summary>
    protected virtual string TracesDirectory => Path.Combine(
        Environment.CurrentDirectory, "playwright-traces");

    /// <summary>
    /// Starts tracing at the beginning of each test (if EnableTracing is true).
    /// </summary>
    protected async Task StartTracingAsync()
    {
        if (!EnableTracing) return;

        await Context.Tracing.StartAsync(new()
        {
            Screenshots = true,
            Snapshots = true,
            Sources = true
        });
    }

    /// <summary>
    /// Stops tracing and saves trace file only if test failed (if EnableTracing is true).
    /// </summary>
    protected async Task StopTracingAsync()
    {
        if (!EnableTracing) return;

        var testContext = TestContext;
        var failed = testContext?.CurrentTestOutcome is
            UnitTestOutcome.Failed or
            UnitTestOutcome.Error or
            UnitTestOutcome.Timeout or
            UnitTestOutcome.Aborted;

        string? tracePath = null;
        if (failed == true && testContext != null)
        {
            Directory.CreateDirectory(TracesDirectory);
            var sanitizedName = SanitizeFileName($"{testContext.FullyQualifiedTestClassName}.{testContext.TestName}");
            tracePath = Path.Combine(TracesDirectory, $"{sanitizedName}.zip");
            Console.WriteLine($"[Trace] Test failed, saving trace to: {tracePath}");
        }

        await Context.Tracing.StopAsync(new() { Path = tracePath });

        // Also capture a screenshot on failure for quick visual inspection
        if (failed == true && testContext != null)
        {
            try
            {
                var screenshotPath = Path.Combine(TracesDirectory,
                    SanitizeFileName($"{testContext.TestName}-failure.png"));
                await Page.ScreenshotAsync(new() { Path = screenshotPath, FullPage = true });
                Console.WriteLine($"[Trace] Screenshot saved to: {screenshotPath}");
            }
            catch
            {
                // Best effort - page may be in bad state
            }
        }
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return string.Join("_", name.Split(invalid, StringSplitOptions.RemoveEmptyEntries));
    }
}
