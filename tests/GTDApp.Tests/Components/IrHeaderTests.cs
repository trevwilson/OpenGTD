using Bunit;
using GTDApp.Web.Components.IR;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrHeader - page header with title and optional subtitle/count.
/// </summary>
public class IrHeaderTests : ComponentTestBase
{
    [Test]
    public void RendersHeader_WithTitle()
    {
        // Act
        var cut = Render<IrHeader>(p => p
            .Add(x => x.Title, "Next Actions"));

        // Assert
        var header = cut.Find("div.ir-page-header");
        header.Should().NotBeNull();
        cut.Find(".ir-page-title").TextContent.Should().Be("Next Actions");
    }

    [Test]
    public void RendersSubtitle_WhenProvided()
    {
        // Act
        var cut = Render<IrHeader>(p => p
            .Add(x => x.Title, "Next Actions")
            .Add(x => x.Subtitle, "12 items"));

        // Assert
        cut.Find(".ir-page-subtitle").TextContent.Should().Be("12 items");
    }

    [Test]
    public void OmitsSubtitle_WhenNull()
    {
        // Act
        var cut = Render<IrHeader>(p => p
            .Add(x => x.Title, "Projects"));

        // Assert
        cut.FindAll(".ir-page-subtitle").Should().BeEmpty();
    }

    [Test]
    public void RendersTitleContent_InsteadOfTitle()
    {
        // Act
        var cut = Render<IrHeader>(p => p
            .Add(x => x.Title, "Ignored Title")
            .Add(x => x.TitleContent, (RenderFragment)(b => b.AddMarkupContent(0, "<span>Custom Title</span>"))));

        // Assert
        cut.Find(".ir-page-title span").TextContent.Should().Be("Custom Title");
        cut.Find(".ir-page-title").TextContent.Should().NotContain("Ignored Title");
    }

    [Test]
    public void RendersActions_WhenProvided()
    {
        // Act
        var cut = Render<IrHeader>(p => p
            .Add(x => x.Title, "Projects")
            .Add(x => x.Actions, (RenderFragment)(b => b.AddMarkupContent(0, "<button>New Project</button>"))));

        // Assert
        cut.Find(".ir-page-actions button").TextContent.Should().Be("New Project");
    }

    [Test]
    public void OmitsActions_WhenNotProvided()
    {
        // Act
        var cut = Render<IrHeader>(p => p
            .Add(x => x.Title, "Projects"));

        // Assert
        cut.FindAll(".ir-page-actions").Should().BeEmpty();
    }
}
