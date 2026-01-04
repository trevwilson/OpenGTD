using Bunit;
using GTDApp.Web.Components.IR;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrFormGroup - form field container with label, hint, and validation errors.
/// </summary>
public class IrFormGroupTests : ComponentTestBase
{
    [Test]
    public void RendersFormGroup_WithChildContent()
    {
        // Act
        var cut = Render<IrFormGroup>(p => p
            .AddChildContent("<input type='text' />"));

        // Assert
        var group = cut.Find("div.ir-form-group");
        group.Should().NotBeNull();
        cut.Find("input").Should().NotBeNull();
    }

    [Test]
    public void RendersLabel_WhenProvided()
    {
        // Act
        var cut = Render<IrFormGroup>(p => p
            .Add(x => x.Label, "Title")
            .AddChildContent("<input />"));

        // Assert
        var label = cut.Find("label.ir-label");
        label.TextContent.Should().Be("Title");
    }

    [Test]
    public void OmitsLabel_WhenNull()
    {
        // Act
        var cut = Render<IrFormGroup>(p => p
            .AddChildContent("<input />"));

        // Assert
        cut.FindAll("label").Should().BeEmpty();
    }

    [Test]
    public void RequiredLabel_HasRequiredClass()
    {
        // Act
        var cut = Render<IrFormGroup>(p => p
            .Add(x => x.Label, "Title")
            .Add(x => x.Required, true)
            .AddChildContent("<input />"));

        // Assert
        cut.Find("label").ClassList.Should().Contain("ir-label-required");
    }

    [Test]
    public void RendersHint_WhenProvided()
    {
        // Act
        var cut = Render<IrFormGroup>(p => p
            .Add(x => x.Label, "Description")
            .Add(x => x.Hint, "Optional notes")
            .AddChildContent("<textarea></textarea>"));

        // Assert
        cut.Find("span.ir-hint").TextContent.Should().Be("Optional notes");
    }

    [Test]
    public void RendersErrors_WhenProvided()
    {
        // Act
        var cut = Render<IrFormGroup>(p => p
            .Add(x => x.Label, "Title")
            .Add(x => x.Errors, new[] { "Title is required" })
            .AddChildContent("<input />"));

        // Assert
        cut.Find("div.ir-form-group").ClassList.Should().Contain("has-error");
        cut.Find("span.ir-field-error").TextContent.Should().Be("Title is required");
    }

    [Test]
    public void Errors_HideHint()
    {
        // Act
        var cut = Render<IrFormGroup>(p => p
            .Add(x => x.Label, "Title")
            .Add(x => x.Hint, "This hint should be hidden")
            .Add(x => x.Errors, new[] { "Error shown instead" })
            .AddChildContent("<input />"));

        // Assert
        cut.FindAll("span.ir-hint").Should().BeEmpty();
        cut.Find("span.ir-field-error").Should().NotBeNull();
    }

    [Test]
    public void NoErrors_ShowsHint()
    {
        // Act
        var cut = Render<IrFormGroup>(p => p
            .Add(x => x.Label, "Title")
            .Add(x => x.Hint, "Helpful hint")
            .Add(x => x.Errors, new List<string>())
            .AddChildContent("<input />"));

        // Assert
        cut.Find("span.ir-hint").TextContent.Should().Be("Helpful hint");
        cut.FindAll("span.ir-field-error").Should().BeEmpty();
    }
}
