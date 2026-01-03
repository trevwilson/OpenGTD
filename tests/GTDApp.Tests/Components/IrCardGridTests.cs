using Bunit;
using GTDApp.Web.Components.IR;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrCardGrid - responsive grid container for IrCard components.
/// </summary>
public class IrCardGridTests : ComponentTestBase
{
    [Test]
    public void RendersGrid_WithGridClass()
    {
        // Act
        var cut = Render<IrCardGrid>(p => p
            .AddChildContent("Cards here"));

        // Assert
        var grid = cut.Find("div.ir-grid");
        grid.Should().NotBeNull();
    }

    [Test]
    public void RendersChildContent()
    {
        // Act
        var cut = Render<IrCardGrid>(p => p
            .AddChildContent("<div class='test-card'>Card 1</div><div class='test-card'>Card 2</div>"));

        // Assert
        var cards = cut.FindAll(".test-card");
        cards.Should().HaveCount(2);
    }
}
