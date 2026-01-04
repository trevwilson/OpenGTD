using Bunit;
using GTDApp.Web.Components.IR;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrBadge - small status/category badge.
/// </summary>
public class IrBadgeTests : ComponentTestBase
{
    [Test]
    public void RendersBadge_WithChildContent()
    {
        // Act
        var cut = Render<IrBadge>(p => p
            .AddChildContent("Active"));

        // Assert
        var badge = cut.Find("span.ir-badge");
        badge.Should().NotBeNull();
        badge.TextContent.Should().Contain("Active");
    }

    [Test]
    public void DefaultVariant_IsSuccess()
    {
        // Act
        var cut = Render<IrBadge>(p => p
            .AddChildContent("Test"));

        // Assert
        cut.Find("span").ClassList.Should().Contain("ir-badge-success");
    }

    [Test]
    [Arguments(IrBadgeVariant.Success, "ir-badge-success")]
    [Arguments(IrBadgeVariant.Warning, "ir-badge-warning")]
    [Arguments(IrBadgeVariant.Danger, "ir-badge-danger")]
    [Arguments(IrBadgeVariant.Info, "ir-badge-info")]
    [Arguments(IrBadgeVariant.Neutral, "ir-badge-neutral")]
    public void VariantParameter_AppliesCorrectClass(IrBadgeVariant variant, string expectedClass)
    {
        // Act
        var cut = Render<IrBadge>(p => p
            .Add(x => x.Variant, variant)
            .AddChildContent("Test"));

        // Assert
        cut.Find("span").ClassList.Should().Contain(expectedClass);
    }
}
