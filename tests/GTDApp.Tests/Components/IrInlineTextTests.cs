using Bunit;
using FluentAssertions;
using GTDApp.Web.Components.IR;
using Microsoft.AspNetCore.Components.Web;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrInlineText - click-to-edit single-line text field.
/// </summary>
public class IrInlineTextTests : GTDApp.Tests.Components.ComponentTestBase, System.IDisposable, System.IAsyncDisposable{
    [Test]
    public void DisplayMode_ShowsValue_WhenValueProvided()
    {
        // Arrange & Act
        var cut = Render<IrInlineText>(p => p.Add(x => x.Value, "Test value"));

        // Assert
        cut.Markup.Should().Contain("Test value");
        cut.Find(".ir-inline-text-value").TextContent.Should().Be("Test value");
    }

    [Test]
    public void DisplayMode_ShowsPlaceholder_WhenValueIsEmpty()
    {
        // Arrange & Act
        var cut = Render<IrInlineText>(p => p
            .Add(x => x.Value, null)
            .Add(x => x.Placeholder, "Enter text..."));

        // Assert
        cut.Markup.Should().Contain("Enter text...");
        cut.Find(".ir-inline-text-placeholder").TextContent.Should().Be("Enter text...");
    }

    [Test]
    public void DisplayMode_ShowsDefaultPlaceholder_WhenPlaceholderNotProvided()
    {
        // Arrange & Act
        var cut = Render<IrInlineText>(p => p.Add(x => x.Value, null));

        // Assert
        cut.Markup.Should().Contain("Click to edit...");
    }

    [Test]
    public void DisplayMode_ShowsPencilIcon()
    {
        // Arrange & Act
        var cut = Render<IrInlineText>(p => p.Add(x => x.Value, "Test"));

        // Assert
        cut.Markup.Should().Contain("✎");
        cut.Find(".ir-inline-text-pencil").Should().NotBeNull();
    }

    [Test]
    public void DisplayMode_ShowsKeyboardHint_WhenProvided()
    {
        // Arrange & Act
        var cut = Render<IrInlineText>(p => p
            .Add(x => x.Value, "Test")
            .Add(x => x.KeyboardHint, "Alt+H"));

        // Assert
        cut.Markup.Should().Contain("Alt+H");
        cut.Find(".ir-kbd-sm").TextContent.Should().Be("Alt+H");
    }

    [Test]
    public async Task Click_EntersEditMode()
    {
        // Arrange
        var cut = Render<IrInlineText>(p => p.Add(x => x.Value, "Test value"));

        // Act - Click the display div
        await cut.Find(".ir-inline-text-display").ClickAsync(new());

        // Assert - Should switch to input
        cut.Find("input.ir-inline-text-editing").Should().NotBeNull();
        cut.Find("input").GetAttribute("value").Should().Be("Test value");
    }

    [Test]
    public async Task Click_DoesNotEnterEditMode_WhenReadOnly()
    {
        // Arrange
        var cut = Render<IrInlineText>(p => p
            .Add(x => x.Value, "Test value")
            .Add(x => x.ReadOnly, true));

        // Act - Click the display div
        await cut.Find(".ir-inline-text-display").ClickAsync(new());

        // Assert - Should still be in display mode (no input)
        cut.FindAll("input").Should().BeEmpty();
        cut.Markup.Should().Contain("Test value");
    }

    [Test]
    public async Task Escape_CancelsEdit_WithoutSaving()
    {
        // Arrange
        var valueChanged = false;
        var cut = Render<IrInlineText>(p => p
            .Add(x => x.Value, "Original")
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, _ => valueChanged = true)));

        // Enter edit mode
        await cut.Find(".ir-inline-text-display").ClickAsync(new());
        var input = cut.Find("input");

        // Type new value
        await input.InputAsync(new() { Value = "New value" });

        // Act - Press Escape
        await input.KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });

        // Assert - Should return to display mode without saving
        valueChanged.Should().BeFalse();
        cut.FindAll("input").Should().BeEmpty();
        cut.Markup.Should().Contain("Original");
    }

    [Test]
    public async Task Enter_CommitsEdit()
    {
        // Arrange
        string? newValue = null;
        var cut = Render<IrInlineText>(p => p
            .Add(x => x.Value, "Original")
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, v => newValue = v)));

        // Enter edit mode
        await cut.Find(".ir-inline-text-display").ClickAsync(new());
        var input = cut.Find("input");

        // Type new value
        await input.InputAsync(new() { Value = "New value" });

        // Act - Press Enter
        await input.KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });

        // Assert - Should commit and exit edit mode
        newValue.Should().Be("New value");
        cut.FindAll("input").Should().BeEmpty();
    }

    [Test]
    public async Task Blur_CommitsEdit()
    {
        // Arrange
        string? newValue = null;
        var cut = Render<IrInlineText>(p => p
            .Add(x => x.Value, "Original")
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, v => newValue = v)));

        // Enter edit mode
        await cut.Find(".ir-inline-text-display").ClickAsync(new());
        var input = cut.Find("input");

        // Type new value
        await input.InputAsync(new() { Value = "New value" });

        // Act - Blur the input
        await input.BlurAsync(new());

        // Assert - Should commit and exit edit mode
        newValue.Should().Be("New value");
        cut.FindAll("input").Should().BeEmpty();
    }

    [Test]
    public async Task OnSave_FiresWhenValueChanges()
    {
        // Arrange
        var saveCalled = false;
        var cut = Render<IrInlineText>(p => p
            .Add(x => x.Value, "Original")
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, _ => { }))
            .Add(x => x.OnSave, EventCallback.Factory.Create(this, () => saveCalled = true)));

        // Enter edit mode
        await cut.Find(".ir-inline-text-display").ClickAsync(new());
        var input = cut.Find("input");

        // Type new value
        await input.InputAsync(new() { Value = "New value" });

        // Act - Commit
        await input.KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });

        // Assert
        saveCalled.Should().BeTrue();
    }

    [Test]
    public async Task OnSave_DoesNotFireWhenValueUnchanged()
    {
        // Arrange
        var saveCalled = false;
        var cut = Render<IrInlineText>(p => p
            .Add(x => x.Value, "Same value")
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, _ => { }))
            .Add(x => x.OnSave, EventCallback.Factory.Create(this, () => saveCalled = true)));

        // Enter edit mode
        await cut.Find(".ir-inline-text-display").ClickAsync(new());
        var input = cut.Find("input");

        // Don't change value (same as original)
        await input.InputAsync(new() { Value = "Same value" });

        // Act - Commit
        await input.KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });

        // Assert
        saveCalled.Should().BeFalse();
    }

    [Test]
    [Arguments(IrInlineTextSize.Default, "ir-inline-text-default")]
    [Arguments(IrInlineTextSize.Small, "ir-inline-text-small")]
    [Arguments(IrInlineTextSize.Large, "ir-inline-text-large")]
    [Arguments(IrInlineTextSize.Title, "ir-inline-text-title")]
    public void SizeParameter_AppliesCorrectClass(IrInlineTextSize size, string expectedClass)
    {
        // Arrange & Act
        var cut = Render<IrInlineText>(p => p
            .Add(x => x.Value, "Test")
            .Add(x => x.Size, size));

        // Assert
        cut.Find($".{expectedClass}").Should().NotBeNull();
    }

    [Test]
    public async Task EmptyInput_SetsValueToNull()
    {
        // Arrange
        string? newValue = "not null";
        var cut = Render<IrInlineText>(p => p
            .Add(x => x.Value, "Original")
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, v => newValue = v)));

        // Enter edit mode
        await cut.Find(".ir-inline-text-display").ClickAsync(new());
        var input = cut.Find("input");

        // Clear the value
        await input.InputAsync(new() { Value = "" });

        // Act - Commit
        await input.KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });

        // Assert - Should set to null (not empty string)
        newValue.Should().BeNull();
    }
}