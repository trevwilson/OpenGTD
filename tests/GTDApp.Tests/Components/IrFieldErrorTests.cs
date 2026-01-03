using Bunit;
using GTDApp.Web.Components.IR;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrFieldError - inline validation error message for form fields.
/// </summary>
public class IrFieldErrorTests : ComponentTestBase
{
    [Test]
    public void RendersNothing_WhenErrorsIsNull()
    {
        // Act
        var cut = Render<IrFieldError>(p => p
            .Add(x => x.Errors, null));

        // Assert
        cut.Markup.Should().BeEmpty();
    }

    [Test]
    public void RendersNothing_WhenErrorsIsEmpty()
    {
        // Act
        var cut = Render<IrFieldError>(p => p
            .Add(x => x.Errors, new List<string>()));

        // Assert
        cut.Markup.Should().BeEmpty();
    }

    [Test]
    public void RendersSingleError()
    {
        // Act
        var cut = Render<IrFieldError>(p => p
            .Add(x => x.Errors, new[] { "Title is required" }));

        // Assert
        var error = cut.Find("span.ir-field-error");
        error.Should().NotBeNull();
        error.GetAttribute("role").Should().Be("alert");
        error.TextContent.Should().Be("Title is required");
    }

    [Test]
    public void RendersMultipleErrors()
    {
        // Act
        var cut = Render<IrFieldError>(p => p
            .Add(x => x.Errors, new[] { "First error", "Second error", "Third error" }));

        // Assert
        var errors = cut.FindAll("span.ir-field-error");
        errors.Should().HaveCount(3);
        errors[0].TextContent.Should().Be("First error");
        errors[1].TextContent.Should().Be("Second error");
        errors[2].TextContent.Should().Be("Third error");
    }

    [Test]
    public void AllErrors_HaveAlertRole()
    {
        // Act
        var cut = Render<IrFieldError>(p => p
            .Add(x => x.Errors, new[] { "Error 1", "Error 2" }));

        // Assert
        var errors = cut.FindAll("span.ir-field-error");
        foreach (var error in errors)
        {
            error.GetAttribute("role").Should().Be("alert");
        }
    }
}
