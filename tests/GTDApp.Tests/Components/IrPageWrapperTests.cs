using Bunit;
using GTDApp.Web.Components.IR;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrPageWrapper - root wrapper that applies the Ink Depth Refined theme.
/// </summary>
public class IrPageWrapperTests : ComponentTestBase
{
    [Test]
    public void RendersWrapper_WithThemeClasses()
    {
        // Act
        var cut = Render<IrPageWrapper>(p => p
            .AddChildContent("Page content"));

        // Assert
        var wrapper = cut.Find("div");
        wrapper.ClassList.Should().Contain("theme-ink-refined");
        wrapper.ClassList.Should().Contain("ir-page");
    }

    [Test]
    public void RendersChildContent()
    {
        // Act
        var cut = Render<IrPageWrapper>(p => p
            .AddChildContent("<h1>My Page</h1>"));

        // Assert
        cut.Find("h1").TextContent.Should().Be("My Page");
    }
}
