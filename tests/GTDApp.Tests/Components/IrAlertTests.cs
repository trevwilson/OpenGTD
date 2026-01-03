using Bunit;
using GTDApp.Web.Components.IR;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrAlert - alert/notification banner with icon and message.
/// </summary>
public class IrAlertTests : ComponentTestBase
{
    [Test]
    public void RendersAlert_WithMessage()
    {
        // Act
        var cut = Render<IrAlert>(p => p
            .AddChildContent("This is an alert message."));

        // Assert
        var alert = cut.Find("div.ir-alert");
        alert.Should().NotBeNull();
        alert.GetAttribute("role").Should().Be("alert");
        cut.Find(".ir-alert-message").TextContent.Should().Contain("This is an alert message.");
    }

    [Test]
    public void RendersTitle_WhenProvided()
    {
        // Act
        var cut = Render<IrAlert>(p => p
            .Add(x => x.Title, "Warning")
            .AddChildContent("Check your input."));

        // Assert
        cut.Find(".ir-alert-title").TextContent.Should().Be("Warning");
    }

    [Test]
    public void OmitsTitle_WhenNull()
    {
        // Act
        var cut = Render<IrAlert>(p => p
            .AddChildContent("Message only."));

        // Assert
        cut.FindAll(".ir-alert-title").Should().BeEmpty();
    }

    [Test]
    public void DefaultVariant_IsInfo()
    {
        // Act
        var cut = Render<IrAlert>(p => p
            .AddChildContent("Test"));

        // Assert
        cut.Find("div.ir-alert").ClassList.Should().Contain("ir-alert-info");
    }

    [Test]
    [Arguments(IrAlertVariant.Info, "ir-alert-info")]
    [Arguments(IrAlertVariant.Success, "ir-alert-success")]
    [Arguments(IrAlertVariant.Warning, "ir-alert-warning")]
    [Arguments(IrAlertVariant.Danger, "ir-alert-danger")]
    public void VariantParameter_AppliesCorrectClass(IrAlertVariant variant, string expectedClass)
    {
        // Act
        var cut = Render<IrAlert>(p => p
            .Add(x => x.Variant, variant)
            .AddChildContent("Test"));

        // Assert
        cut.Find("div.ir-alert").ClassList.Should().Contain(expectedClass);
    }

    [Test]
    public void RendersIcon_ForEachVariant()
    {
        // Act & Assert - each variant should have an SVG icon
        foreach (var variant in Enum.GetValues<IrAlertVariant>())
        {
            var cut = Render<IrAlert>(p => p
                .Add(x => x.Variant, variant)
                .AddChildContent("Test"));

            cut.Find(".ir-alert-icon svg").Should().NotBeNull();
        }
    }
}
