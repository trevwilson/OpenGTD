using Bunit;
using FluentAssertions;
using GTDApp.Web.Components.IR;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrCheckbox - styled checkbox with label and two-way binding.
/// </summary>
public class IrCheckboxTests : ComponentTestBase
{
    [Test]
    public void RendersCheckbox_WithLabel()
    {
        // Act
        var cut = Render<IrCheckbox>(p => p
            .Add(x => x.Label, "Accept terms"));

        // Assert
        cut.Find("label.ir-checkbox").Should().NotBeNull();
        cut.Find("input[type='checkbox']").Should().NotBeNull();
        cut.Markup.Should().Contain("Accept terms");
    }

    [Test]
    public void CheckboxIsChecked_WhenValueIsTrue()
    {
        // Act
        var cut = Render<IrCheckbox>(p => p
            .Add(x => x.Value, true)
            .Add(x => x.Label, "Test"));

        // Assert
        var checkbox = cut.Find("input[type='checkbox']");
        checkbox.HasAttribute("checked").Should().BeTrue();
    }

    [Test]
    public void CheckboxIsUnchecked_WhenValueIsFalse()
    {
        // Act
        var cut = Render<IrCheckbox>(p => p
            .Add(x => x.Value, false)
            .Add(x => x.Label, "Test"));

        // Assert
        var checkbox = cut.Find("input[type='checkbox']");
        checkbox.HasAttribute("checked").Should().BeFalse();
    }

    [Test]
    public async Task Click_FiresValueChanged()
    {
        // Arrange
        bool? capturedValue = null;
        var cut = Render<IrCheckbox>(p => p
            .Add(x => x.Value, false)
            .Add(x => x.Label, "Toggle me")
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<bool>(this, v => capturedValue = v)));

        // Act
        var checkbox = cut.Find("input[type='checkbox']");
        await checkbox.ChangeAsync(new ChangeEventArgs { Value = true });

        // Assert
        capturedValue.Should().BeTrue();
    }

    [Test]
    public void DisabledCheckbox_HasDisabledAttribute()
    {
        // Act
        var cut = Render<IrCheckbox>(p => p
            .Add(x => x.Value, false)
            .Add(x => x.Label, "Disabled")
            .Add(x => x.Disabled, true));

        // Assert
        cut.Find("input[type='checkbox']").HasAttribute("disabled").Should().BeTrue();
    }

    [Test]
    public void RendersEmptySpan_WhenNoLabel()
    {
        // Act
        var cut = Render<IrCheckbox>(p => p
            .Add(x => x.Value, false));

        // Assert
        var span = cut.Find("label.ir-checkbox span");
        span.TextContent.Should().BeEmpty();
    }
}
