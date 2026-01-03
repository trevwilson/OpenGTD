using Bunit;
using GTDApp.Web.Components.IR;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrTag - inline tag for context, project, or deadline display.
/// </summary>
public class IrTagTests : ComponentTestBase
{
    [Test]
    public void RendersTag_WithChildContent()
    {
        // Act
        var cut = Render<IrTag>(p => p
            .AddChildContent("@work"));

        // Assert
        var tag = cut.Find("span.ir-tag");
        tag.Should().NotBeNull();
        tag.TextContent.Should().Contain("@work");
    }

    [Test]
    public void DefaultType_HasNoTypeClass()
    {
        // Act
        var cut = Render<IrTag>(p => p
            .AddChildContent("Test"));

        // Assert
        var tag = cut.Find("span.ir-tag");
        tag.ClassList.Should().NotContain("ir-tag-context");
        tag.ClassList.Should().NotContain("ir-tag-project");
        tag.ClassList.Should().NotContain("ir-tag-deadline");
    }

    [Test]
    [Arguments(IrTagType.Default, "")]
    [Arguments(IrTagType.Context, "ir-tag-context")]
    [Arguments(IrTagType.Project, "ir-tag-project")]
    [Arguments(IrTagType.Deadline, "ir-tag-deadline")]
    [Arguments(IrTagType.Energy, "ir-tag-energy")]
    public void TypeParameter_AppliesCorrectClass(IrTagType type, string expectedClass)
    {
        // Act
        var cut = Render<IrTag>(p => p
            .Add(x => x.Type, type)
            .AddChildContent("Test"));

        // Assert
        var tag = cut.Find("span.ir-tag");
        if (!string.IsNullOrEmpty(expectedClass))
        {
            tag.ClassList.Should().Contain(expectedClass);
        }
    }

    [Test]
    public void RendersIcon_WhenProvided()
    {
        // Act
        var cut = Render<IrTag>(p => p
            .Add(x => x.Icon, "📍")
            .AddChildContent("@office"));

        // Assert
        cut.Find(".ir-tag-icon").TextContent.Should().Be("📍");
    }

    [Test]
    public void OmitsIcon_WhenNotProvided()
    {
        // Act
        var cut = Render<IrTag>(p => p
            .AddChildContent("No icon"));

        // Assert
        cut.FindAll(".ir-tag-icon").Should().BeEmpty();
    }
}
