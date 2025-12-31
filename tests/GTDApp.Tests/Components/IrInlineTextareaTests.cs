using Bunit;
using FluentAssertions;
using GTDApp.Web.Components.IR;
using Microsoft.AspNetCore.Components.Web;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrInlineTextarea - click-to-edit multi-line text field.
/// Key difference from IrInlineText: Enter creates newlines instead of committing.
/// </summary>
public class IrInlineTextareaTests : GTDApp.Tests.Components.ComponentTestBase, System.IDisposable, System.IAsyncDisposable{
    [Test]
    public void DisplayMode_ShowsValue_WhenValueProvided()
    {
        // Arrange & Act
        var cut = Render<IrInlineTextarea>(p => p.Add(x => x.Value, "Multi-line\ntext value"));

        // Assert
        cut.Markup.Should().Contain("Multi-line");
        cut.Find(".ir-inline-textarea-value").TextContent.Should().Contain("Multi-line");
    }

    [Test]
    public void DisplayMode_ShowsPlaceholder_WhenValueIsEmpty()
    {
        // Arrange & Act
        var cut = Render<IrInlineTextarea>(p => p
            .Add(x => x.Value, null)
            .Add(x => x.Placeholder, "Add notes..."));

        // Assert
        cut.Markup.Should().Contain("Add notes...");
        cut.Find(".ir-inline-textarea-placeholder").TextContent.Should().Be("Add notes...");
    }

    [Test]
    public void DisplayMode_ShowsDefaultPlaceholder_WhenPlaceholderNotProvided()
    {
        // Arrange & Act
        var cut = Render<IrInlineTextarea>(p => p.Add(x => x.Value, null));

        // Assert
        cut.Markup.Should().Contain("Click to add...");
    }

    [Test]
    public void DisplayMode_ShowsPencilIcon()
    {
        // Arrange & Act
        var cut = Render<IrInlineTextarea>(p => p.Add(x => x.Value, "Test"));

        // Assert
        cut.Markup.Should().Contain("✎");
        cut.Find(".ir-inline-textarea-hint").Should().NotBeNull();
    }

    [Test]
    public async Task Click_EntersEditMode()
    {
        // Arrange
        var cut = Render<IrInlineTextarea>(p => p.Add(x => x.Value, "Test value"));

        // Act - Click the display div
        await cut.Find(".ir-inline-textarea-display").ClickAsync(new());

        // Assert - Should switch to textarea
        var textarea = cut.Find("textarea.ir-inline-textarea-editing");
        textarea.Should().NotBeNull();
        textarea.TextContent.Should().Be("Test value");
    }

    [Test]
    public async Task Click_DoesNotEnterEditMode_WhenReadOnly()
    {
        // Arrange
        var cut = Render<IrInlineTextarea>(p => p
            .Add(x => x.Value, "Test value")
            .Add(x => x.ReadOnly, true));

        // Act - Click the display div
        await cut.Find(".ir-inline-textarea-display").ClickAsync(new());

        // Assert - Should still be in display mode (no textarea)
        cut.FindAll("textarea").Should().BeEmpty();
        cut.Markup.Should().Contain("Test value");
    }

    [Test]
    public async Task Escape_CancelsEdit_WithoutSaving()
    {
        // Arrange
        var valueChanged = false;
        var cut = Render<IrInlineTextarea>(p => p
            .Add(x => x.Value, "Original")
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, _ => valueChanged = true)));

        // Enter edit mode
        await cut.Find(".ir-inline-textarea-display").ClickAsync(new());
        var textarea = cut.Find("textarea");

        // Type new value
        await textarea.InputAsync(new() { Value = "New value" });

        // Act - Press Escape
        await textarea.KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });

        // Assert - Should return to display mode without saving
        valueChanged.Should().BeFalse();
        cut.FindAll("textarea").Should().BeEmpty();
        cut.Markup.Should().Contain("Original");
    }

    [Test]
    public async Task Enter_DoesNotCommit_AllowsNewlines()
    {
        // Arrange - This is the key difference from IrInlineText
        var valueChanged = false;
        var cut = Render<IrInlineTextarea>(p => p
            .Add(x => x.Value, "Line 1")
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, _ => valueChanged = true)));

        // Enter edit mode
        await cut.Find(".ir-inline-textarea-display").ClickAsync(new());
        var textarea = cut.Find("textarea");

        // Act - Press Enter (should NOT commit)
        await textarea.KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });

        // Assert - Should still be in edit mode
        valueChanged.Should().BeFalse();
        cut.FindAll("textarea").Should().NotBeEmpty();
    }

    [Test]
    public async Task Blur_CommitsEdit()
    {
        // Arrange
        string? newValue = null;
        var cut = Render<IrInlineTextarea>(p => p
            .Add(x => x.Value, "Original")
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, v => newValue = v)));

        // Enter edit mode
        await cut.Find(".ir-inline-textarea-display").ClickAsync(new());
        var textarea = cut.Find("textarea");

        // Type new value
        await textarea.InputAsync(new() { Value = "New value" });

        // Act - Blur the textarea
        await textarea.BlurAsync(new());

        // Assert - Should commit and exit edit mode
        newValue.Should().Be("New value");
        cut.FindAll("textarea").Should().BeEmpty();
    }

    [Test]
    public async Task OnSave_FiresWhenValueChanges()
    {
        // Arrange
        var saveCalled = false;
        var cut = Render<IrInlineTextarea>(p => p
            .Add(x => x.Value, "Original")
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, _ => { }))
            .Add(x => x.OnSave, EventCallback.Factory.Create(this, () => saveCalled = true)));

        // Enter edit mode
        await cut.Find(".ir-inline-textarea-display").ClickAsync(new());
        var textarea = cut.Find("textarea");

        // Type new value
        await textarea.InputAsync(new() { Value = "New value" });

        // Act - Commit via blur
        await textarea.BlurAsync(new());

        // Assert
        saveCalled.Should().BeTrue();
    }

    [Test]
    [Arguments(1)]
    [Arguments(3)]
    [Arguments(5)]
    [Arguments(10)]
    public async Task RowsParameter_SetsTextareaRows(int rows)
    {
        // Arrange
        var cut = Render<IrInlineTextarea>(p => p
            .Add(x => x.Value, "Test")
            .Add(x => x.Rows, rows));

        // Enter edit mode
        await cut.Find(".ir-inline-textarea-display").ClickAsync(new());

        // Assert
        var textarea = cut.Find("textarea");
        textarea.GetAttribute("rows").Should().Be(rows.ToString());
    }

    [Test]
    public async Task EmptyInput_SetsValueToNull()
    {
        // Arrange
        string? newValue = "not null";
        var cut = Render<IrInlineTextarea>(p => p
            .Add(x => x.Value, "Original")
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, v => newValue = v)));

        // Enter edit mode
        await cut.Find(".ir-inline-textarea-display").ClickAsync(new());
        var textarea = cut.Find("textarea");

        // Clear the value
        await textarea.InputAsync(new() { Value = "" });

        // Act - Commit via blur
        await textarea.BlurAsync(new());

        // Assert - Should set to null (not empty string)
        newValue.Should().BeNull();
    }
}