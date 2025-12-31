using Bunit;
using FluentAssertions;
using GTDApp.Web.Components.IR;
using Microsoft.AspNetCore.Components.Web;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrInput - styled text input with two-way binding.
/// </summary>
public class IrInputTests : ComponentTestBase
{
    #region Basic Rendering

    [Test]
    public void RendersInput_WithValue()
    {
        // Act
        var cut = Render<IrInput>(p => p
            .Add(x => x.Value, "Hello World"));

        // Assert
        cut.Find("input.ir-input").GetAttribute("value").Should().Be("Hello World");
    }

    [Test]
    public void RendersInput_WithPlaceholder()
    {
        // Act
        var cut = Render<IrInput>(p => p
            .Add(x => x.Placeholder, "Enter text..."));

        // Assert
        cut.Find("input").GetAttribute("placeholder").Should().Be("Enter text...");
    }

    [Test]
    public void RendersInput_WithType()
    {
        // Act
        var cut = Render<IrInput>(p => p
            .Add(x => x.Type, "email"));

        // Assert
        cut.Find("input").GetAttribute("type").Should().Be("email");
    }

    [Test]
    public void DefaultType_IsText()
    {
        // Act
        var cut = Render<IrInput>();

        // Assert
        cut.Find("input").GetAttribute("type").Should().Be("text");
    }

    #endregion

    #region Disabled/ReadOnly

    [Test]
    public void DisabledInput_HasDisabledAttribute()
    {
        // Act
        var cut = Render<IrInput>(p => p
            .Add(x => x.Disabled, true));

        // Assert
        cut.Find("input").HasAttribute("disabled").Should().BeTrue();
    }

    [Test]
    public void ReadOnlyInput_HasReadOnlyAttribute()
    {
        // Act
        var cut = Render<IrInput>(p => p
            .Add(x => x.ReadOnly, true));

        // Assert
        cut.Find("input").HasAttribute("readonly").Should().BeTrue();
    }

    #endregion

    #region Value Binding - Non-Immediate

    [Test]
    public async Task Change_FiresValueChanged_WhenNotImmediate()
    {
        // Arrange
        string? capturedValue = null;
        var cut = Render<IrInput>(p => p
            .Add(x => x.Value, "")
            .Add(x => x.Immediate, false)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, v => capturedValue = v)));

        // Act - change event (blur)
        var input = cut.Find("input");
        await input.ChangeAsync(new ChangeEventArgs { Value = "New value" });

        // Assert
        capturedValue.Should().Be("New value");
    }

    [Test]
    public async Task Input_DoesNotFireValueChanged_WhenNotImmediate()
    {
        // Arrange
        string? capturedValue = null;
        var cut = Render<IrInput>(p => p
            .Add(x => x.Value, "")
            .Add(x => x.Immediate, false)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, v => capturedValue = v)));

        // Act - input event (keystroke)
        var input = cut.Find("input");
        await input.InputAsync(new ChangeEventArgs { Value = "Typing..." });

        // Assert - should NOT fire
        capturedValue.Should().BeNull();
    }

    #endregion

    #region Value Binding - Immediate

    [Test]
    public async Task Input_FiresValueChanged_WhenImmediate()
    {
        // Arrange
        string? capturedValue = null;
        var cut = Render<IrInput>(p => p
            .Add(x => x.Value, "")
            .Add(x => x.Immediate, true)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, v => capturedValue = v)));

        // Act - input event (keystroke)
        var input = cut.Find("input");
        await input.InputAsync(new ChangeEventArgs { Value = "Typing..." });

        // Assert
        capturedValue.Should().Be("Typing...");
    }

    [Test]
    public async Task Change_DoesNotFireValueChanged_WhenImmediate()
    {
        // Arrange
        string? capturedValue = null;
        var cut = Render<IrInput>(p => p
            .Add(x => x.Value, "")
            .Add(x => x.Immediate, true)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, v => capturedValue = v)));

        // Act - change event (blur)
        var input = cut.Find("input");
        await input.ChangeAsync(new ChangeEventArgs { Value = "Blur value" });

        // Assert - should NOT fire (only input fires in immediate mode)
        capturedValue.Should().BeNull();
    }

    #endregion

    #region OnEnter Callback

    [Test]
    public async Task Enter_FiresOnEnterCallback()
    {
        // Arrange
        var enterFired = false;
        var cut = Render<IrInput>(p => p
            .Add(x => x.Value, "Test")
            .Add(x => x.OnEnter, EventCallback.Factory.Create(this, () => enterFired = true)));

        // Act
        var input = cut.Find("input");
        await input.KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });

        // Assert
        enterFired.Should().BeTrue();
    }

    [Test]
    public async Task OtherKeys_DoNotFireOnEnter()
    {
        // Arrange
        var enterFired = false;
        var cut = Render<IrInput>(p => p
            .Add(x => x.Value, "Test")
            .Add(x => x.OnEnter, EventCallback.Factory.Create(this, () => enterFired = true)));

        // Act
        var input = cut.Find("input");
        await input.KeyDownAsync(new KeyboardEventArgs { Key = "Tab" });

        // Assert
        enterFired.Should().BeFalse();
    }

    #endregion
}
