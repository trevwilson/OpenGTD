using Bunit;
using GTDApp.Web.Components.IR;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrEmpty - empty state placeholder with icon, title, description, and optional action.
/// </summary>
public class IrEmptyTests : ComponentTestBase
{
    [Test]
    public void RendersEmpty_WithTitle()
    {
        // Act
        var cut = Render<IrEmpty>(p => p
            .Add(x => x.Title, "No tasks"));

        // Assert
        var empty = cut.Find("div.ir-empty");
        empty.Should().NotBeNull();
        cut.Find(".ir-empty-title").TextContent.Should().Be("No tasks");
    }

    [Test]
    public void RendersDescription_WhenProvided()
    {
        // Act
        var cut = Render<IrEmpty>(p => p
            .Add(x => x.Title, "No tasks")
            .Add(x => x.Description, "You're all caught up!"));

        // Assert
        cut.Find(".ir-empty-desc").TextContent.Should().Be("You're all caught up!");
    }

    [Test]
    public void OmitsDescription_WhenNull()
    {
        // Act
        var cut = Render<IrEmpty>(p => p
            .Add(x => x.Title, "No tasks"));

        // Assert
        cut.FindAll(".ir-empty-desc").Should().BeEmpty();
    }

    [Test]
    public void RendersIcon_WhenProvided()
    {
        // Act
        var cut = Render<IrEmpty>(p => p
            .Add(x => x.Title, "No tasks")
            .Add(x => x.Icon, (RenderFragment)(b => b.AddContent(0, "✓"))));

        // Assert
        cut.Find(".ir-empty-icon").TextContent.Should().Contain("✓");
    }

    [Test]
    public void OmitsIcon_WhenNotProvided()
    {
        // Act
        var cut = Render<IrEmpty>(p => p
            .Add(x => x.Title, "No tasks"));

        // Assert
        cut.FindAll(".ir-empty-icon").Should().BeEmpty();
    }

    [Test]
    public void RendersAction_WhenProvided()
    {
        // Act
        var cut = Render<IrEmpty>(p => p
            .Add(x => x.Title, "No tasks")
            .Add(x => x.Action, (RenderFragment)(b => b.AddMarkupContent(0, "<button>Create</button>"))));

        // Assert
        cut.Find("button").TextContent.Should().Be("Create");
    }

    [Test]
    public void OmitsAction_WhenNotProvided()
    {
        // Act
        var cut = Render<IrEmpty>(p => p
            .Add(x => x.Title, "No tasks"));

        // Assert
        cut.FindAll("button").Should().BeEmpty();
    }
}
