using Bunit;
using GTDApp.Web.Components.IR;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrTabs and IrTab - horizontal tab bar with tabs.
/// </summary>
public class IrTabsTests : ComponentTestBase
{
    [Test]
    public void IrTabs_RendersWithTablistRole()
    {
        // Act
        var cut = Render<IrTabs>(p => p
            .AddChildContent("Tabs here"));

        // Assert
        var tabs = cut.Find("div.ir-tabs");
        tabs.Should().NotBeNull();
        tabs.GetAttribute("role").Should().Be("tablist");
    }

    [Test]
    public void IrTabs_RendersChildContent()
    {
        // Act
        var cut = Render<IrTabs>(p => p
            .AddChildContent("<button class='ir-tab'>Tab 1</button><button class='ir-tab'>Tab 2</button>"));

        // Assert
        cut.FindAll(".ir-tab").Should().HaveCount(2);
    }

    [Test]
    public void IrTab_RendersWithLabel()
    {
        // Act
        var cut = Render<IrTab>(p => p
            .Add(x => x.Label, "Active"));

        // Assert
        var tab = cut.Find("button.ir-tab");
        tab.Should().NotBeNull();
        tab.GetAttribute("role").Should().Be("tab");
        tab.TextContent.Should().Contain("Active");
    }

    [Test]
    public void IrTab_ActiveState_HasActiveClass()
    {
        // Act
        var cut = Render<IrTab>(p => p
            .Add(x => x.Label, "Active")
            .Add(x => x.Active, true));

        // Assert
        var tab = cut.Find("button.ir-tab");
        tab.ClassList.Should().Contain("active");
        tab.GetAttribute("aria-selected").Should().Be("true");
    }

    [Test]
    public void IrTab_InactiveState_NoActiveClass()
    {
        // Act
        var cut = Render<IrTab>(p => p
            .Add(x => x.Label, "Inactive")
            .Add(x => x.Active, false));

        // Assert
        var tab = cut.Find("button.ir-tab");
        tab.ClassList.Should().NotContain("active");
        tab.GetAttribute("aria-selected").Should().Be("false");
    }

    [Test]
    public void IrTab_RendersCount_WhenProvided()
    {
        // Act
        var cut = Render<IrTab>(p => p
            .Add(x => x.Label, "All")
            .Add(x => x.Count, 42));

        // Assert
        cut.Find(".ir-tab-count").TextContent.Should().Be("42");
    }

    [Test]
    public void IrTab_OmitsCount_WhenNull()
    {
        // Act
        var cut = Render<IrTab>(p => p
            .Add(x => x.Label, "All"));

        // Assert
        cut.FindAll(".ir-tab-count").Should().BeEmpty();
    }

    [Test]
    public async Task IrTab_Click_FiresOnClick()
    {
        // Arrange
        var clicked = false;
        var cut = Render<IrTab>(p => p
            .Add(x => x.Label, "Click me")
            .Add(x => x.OnClick, EventCallback.Factory.Create(this, () => clicked = true)));

        // Act
        await cut.Find("button").ClickAsync(new());

        // Assert
        clicked.Should().BeTrue();
    }

    [Test]
    public void IrTab_IsButton()
    {
        // Act
        var cut = Render<IrTab>(p => p
            .Add(x => x.Label, "Tab"));

        // Assert
        cut.Find("button").GetAttribute("type").Should().Be("button");
    }
}
