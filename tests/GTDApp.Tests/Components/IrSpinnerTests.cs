using Bunit;
using GTDApp.Web.Components.IR;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrSpinner - loading spinner with optional size variants.
/// </summary>
public class IrSpinnerTests : ComponentTestBase
{
    [Test]
    public void RendersSpinner_WithAccessibilityAttributes()
    {
        // Act
        var cut = Render<IrSpinner>();

        // Assert
        var spinner = cut.Find("div.ir-spinner");
        spinner.Should().NotBeNull();
        spinner.GetAttribute("role").Should().Be("status");
        spinner.GetAttribute("aria-label").Should().Be("Loading");
    }

    [Test]
    public void DefaultSize_HasNoSizeClass()
    {
        // Act
        var cut = Render<IrSpinner>();

        // Assert
        var spinner = cut.Find("div.ir-spinner");
        spinner.ClassList.Should().NotContain("ir-spinner-sm");
        spinner.ClassList.Should().NotContain("ir-spinner-lg");
    }

    [Test]
    [Arguments(IrSpinnerSize.Default, "")]
    [Arguments(IrSpinnerSize.Small, "ir-spinner-sm")]
    [Arguments(IrSpinnerSize.Large, "ir-spinner-lg")]
    public void SizeParameter_AppliesCorrectClass(IrSpinnerSize size, string expectedClass)
    {
        // Act
        var cut = Render<IrSpinner>(p => p
            .Add(x => x.Size, size));

        // Assert
        var spinner = cut.Find("div.ir-spinner");
        if (!string.IsNullOrEmpty(expectedClass))
        {
            spinner.ClassList.Should().Contain(expectedClass);
        }
    }
}
