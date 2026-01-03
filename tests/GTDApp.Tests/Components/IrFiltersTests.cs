using Bunit;
using GTDApp.Web.Components.IR;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrFilters and IrFilterGroup - filter container and labeled filter controls.
/// </summary>
public class IrFiltersTests : ComponentTestBase
{
    [Test]
    public void IrFilters_RendersContainer()
    {
        // Act
        var cut = Render<IrFilters>(p => p
            .AddChildContent("Filters here"));

        // Assert
        var container = cut.Find("div.ir-filters");
        container.Should().NotBeNull();
    }

    [Test]
    public void IrFilters_RendersChildContent()
    {
        // Act
        var cut = Render<IrFilters>(p => p
            .AddChildContent("<div class='test-filter'>Filter 1</div><div class='test-filter'>Filter 2</div>"));

        // Assert
        cut.FindAll(".test-filter").Should().HaveCount(2);
    }

    [Test]
    public void IrFilterGroup_RendersWithLabel()
    {
        // Act
        var cut = Render<IrFilterGroup>(p => p
            .Add(x => x.Label, "Context")
            .AddChildContent("<select></select>"));

        // Assert
        var group = cut.Find("div.ir-filter-group");
        group.Should().NotBeNull();
        cut.Find("label.ir-filter-label").TextContent.Should().Be("Context");
    }

    [Test]
    public void IrFilterGroup_OmitsLabel_WhenNull()
    {
        // Act
        var cut = Render<IrFilterGroup>(p => p
            .AddChildContent("<select></select>"));

        // Assert
        cut.FindAll("label").Should().BeEmpty();
    }

    [Test]
    public void IrFilterGroup_RendersChildContent()
    {
        // Act
        var cut = Render<IrFilterGroup>(p => p
            .Add(x => x.Label, "Priority")
            .AddChildContent("<select class='test-select'><option>High</option></select>"));

        // Assert
        cut.Find("select.test-select").Should().NotBeNull();
    }
}
