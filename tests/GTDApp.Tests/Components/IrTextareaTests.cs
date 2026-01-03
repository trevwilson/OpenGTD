using Bunit;
using GTDApp.Web.Components.IR;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrTextarea - styled textarea with two-way binding.
/// </summary>
public class IrTextareaTests : ComponentTestBase
{
    [Test]
    public void RendersTextarea_WithValue()
    {
        // Act
        var cut = Render<IrTextarea>(p => p
            .Add(x => x.Value, "Initial text"));

        // Assert
        var textarea = cut.Find("textarea.ir-textarea");
        textarea.Should().NotBeNull();
        textarea.TextContent.Should().Be("Initial text");
    }

    [Test]
    public void DefaultRows_IsThree()
    {
        // Act
        var cut = Render<IrTextarea>();

        // Assert
        cut.Find("textarea").GetAttribute("rows").Should().Be("3");
    }

    [Test]
    public void RowsParameter_SetsRowsAttribute()
    {
        // Act
        var cut = Render<IrTextarea>(p => p
            .Add(x => x.Rows, 6));

        // Assert
        cut.Find("textarea").GetAttribute("rows").Should().Be("6");
    }

    [Test]
    public void Placeholder_SetsPlaceholderAttribute()
    {
        // Act
        var cut = Render<IrTextarea>(p => p
            .Add(x => x.Placeholder, "Enter notes..."));

        // Assert
        cut.Find("textarea").GetAttribute("placeholder").Should().Be("Enter notes...");
    }

    [Test]
    public void Disabled_SetsDisabledAttribute()
    {
        // Act
        var cut = Render<IrTextarea>(p => p
            .Add(x => x.Disabled, true));

        // Assert
        cut.Find("textarea").HasAttribute("disabled").Should().BeTrue();
    }

    [Test]
    public void ReadOnly_SetsReadonlyAttribute()
    {
        // Act
        var cut = Render<IrTextarea>(p => p
            .Add(x => x.ReadOnly, true));

        // Assert
        cut.Find("textarea").HasAttribute("readonly").Should().BeTrue();
    }

    [Test]
    public async Task Change_FiresValueChanged_WhenNotImmediate()
    {
        // Arrange
        string? capturedValue = null;
        var cut = Render<IrTextarea>(p => p
            .Add(x => x.Value, "")
            .Add(x => x.Immediate, false)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, v => capturedValue = v)));

        // Act
        await cut.Find("textarea").ChangeAsync(new ChangeEventArgs { Value = "New text" });

        // Assert
        capturedValue.Should().Be("New text");
    }

    [Test]
    public async Task Input_FiresValueChanged_WhenImmediate()
    {
        // Arrange
        string? capturedValue = null;
        var cut = Render<IrTextarea>(p => p
            .Add(x => x.Value, "")
            .Add(x => x.Immediate, true)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, v => capturedValue = v)));

        // Act
        await cut.Find("textarea").InputAsync(new ChangeEventArgs { Value = "Typing..." });

        // Assert
        capturedValue.Should().Be("Typing...");
    }

    [Test]
    public async Task Input_DoesNotFireValueChanged_WhenNotImmediate()
    {
        // Arrange
        string? capturedValue = null;
        var cut = Render<IrTextarea>(p => p
            .Add(x => x.Value, "")
            .Add(x => x.Immediate, false)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, v => capturedValue = v)));

        // Act
        await cut.Find("textarea").InputAsync(new ChangeEventArgs { Value = "Typing..." });

        // Assert
        capturedValue.Should().BeNull();
    }
}
