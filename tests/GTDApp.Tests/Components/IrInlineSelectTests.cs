using Bunit;
using FluentAssertions;
using GTDApp.Features.Projects;
using GTDApp.Shared;
using GTDApp.Web.Components.IR;
using Xunit;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrInlineSelect - badge-styled dropdown for enums and other values.
/// Unlike other inline components, this is always editable (no click-to-edit).
/// </summary>
public class IrInlineSelectTests : ComponentTestBase
{
    [Fact]
    public void RendersSelectElement()
    {
        // Arrange & Act
        var cut = Render<IrInlineSelect<Priority>>(p => p
            .Add(x => x.Value, Priority.Normal)
            .AddChildContent(@"
                <option value=""Low"">Low</option>
                <option value=""Normal"">Normal</option>
                <option value=""High"">High</option>
                <option value=""Urgent"">Urgent</option>
            "));

        // Assert
        cut.Find("select.ir-inline-select").Should().NotBeNull();
    }

    [Fact]
    public void RendersChildOptions()
    {
        // Arrange & Act
        var cut = Render<IrInlineSelect<Priority>>(p => p
            .Add(x => x.Value, Priority.Normal)
            .AddChildContent(@"
                <option value=""Low"">Low</option>
                <option value=""Normal"">Normal</option>
                <option value=""High"">High</option>
                <option value=""Urgent"">Urgent</option>
            "));

        // Assert
        var options = cut.FindAll("option");
        options.Should().HaveCount(4);
    }

    [Fact]
    public void DisabledParameter_DisablesSelect()
    {
        // Arrange & Act
        var cut = Render<IrInlineSelect<Priority>>(p => p
            .Add(x => x.Value, Priority.Normal)
            .Add(x => x.Disabled, true)
            .AddChildContent(@"<option value=""Normal"">Normal</option>"));

        // Assert
        var select = cut.Find("select");
        select.GetAttribute("disabled").Should().NotBeNull();
    }

    [Fact]
    public async Task SelectingValue_FiresValueChanged()
    {
        // Arrange - Use non-nullable type for EventCallback (see CLAUDE.md bUnit gotcha)
        Priority newValue = default;
        var callback = EventCallback.Factory.Create<Priority>(this, (Priority v) => newValue = v);

        var cut = Render<IrInlineSelect<Priority>>(p => p
            .Add(x => x.Value, Priority.Normal)
            .Add(x => x.ValueChanged, callback)
            .AddChildContent(@"
                <option value=""Normal"">Normal</option>
                <option value=""High"">High</option>
            "));

        // Act - Select a different value
        await cut.Find("select").ChangeAsync(new() { Value = "High" });

        // Assert
        newValue.Should().Be(Priority.High);
    }

    [Fact]
    public async Task OnChange_FiresAfterValueChange()
    {
        // Arrange - Use non-nullable type for EventCallback (see CLAUDE.md bUnit gotcha)
        var changeCalled = false;
        var valueChangedCallback = EventCallback.Factory.Create<Priority>(this, (Priority _) => { });
        var onChangeCallback = EventCallback.Factory.Create(this, () => changeCalled = true);

        var cut = Render<IrInlineSelect<Priority>>(p => p
            .Add(x => x.Value, Priority.Normal)
            .Add(x => x.ValueChanged, valueChangedCallback)
            .Add(x => x.OnChange, onChangeCallback)
            .AddChildContent(@"
                <option value=""Normal"">Normal</option>
                <option value=""Urgent"">Urgent</option>
            "));

        // Act
        await cut.Find("select").ChangeAsync(new() { Value = "Urgent" });

        // Assert
        changeCalled.Should().BeTrue();
    }

    [Fact]
    public async Task HandlesIntValues()
    {
        // Arrange
        int newValue = 0;
        var callback = EventCallback.Factory.Create<int>(this, (int v) => newValue = v);

        var cut = Render<IrInlineSelect<int>>(p => p
            .Add(x => x.Value, 1)
            .Add(x => x.ValueChanged, callback)
            .AddChildContent(@"
                <option value=""1"">Option 1</option>
                <option value=""2"">Option 2</option>
                <option value=""3"">Option 3</option>
            "));

        // Act
        await cut.Find("select").ChangeAsync(new() { Value = "3" });

        // Assert
        newValue.Should().Be(3);
    }

    [Fact]
    public async Task HandlesStringValues()
    {
        // Arrange
        string? newValue = null;
        // Note: IrInlineSelect.ValueChanged is EventCallback<TValue?>, so callback must use string?
        var callback = EventCallback.Factory.Create<string?>(this, (string? v) => newValue = v);

        var cut = Render<IrInlineSelect<string>>(p => p
            .Add(x => x.Value, "Option1")
            .Add(x => x.ValueChanged, callback)
            .AddChildContent(@"
                <option value=""Option1"">Option 1</option>
                <option value=""Option2"">Option 2</option>
            "));

        // Act
        await cut.Find("select").ChangeAsync(new() { Value = "Option2" });

        // Assert
        newValue.Should().Be("Option2");
    }

    [Fact]
    public void StatusVariant_AppliesCorrectClass()
    {
        // Arrange & Act
        var cut = Render<IrInlineSelect<ProjectStatus>>(p => p
            .Add(x => x.Value, ProjectStatus.Active)
            .Add(x => x.Variant, IrInlineSelectVariant.Status)
            .AddChildContent(@"<option value=""Active"">Active</option>"));

        // Assert
        cut.Find("select.ir-inline-select-status").Should().NotBeNull();
    }

    [Fact]
    public void PriorityVariant_AppliesCorrectClass()
    {
        // Arrange & Act
        var cut = Render<IrInlineSelect<Priority>>(p => p
            .Add(x => x.Value, Priority.High)
            .Add(x => x.Variant, IrInlineSelectVariant.Priority)
            .AddChildContent(@"<option value=""High"">High</option>"));

        // Assert
        cut.Find("select.ir-inline-select-priority").Should().NotBeNull();
    }

    [Theory]
    [InlineData(ProjectStatus.Active, "ir-inline-select-active")]
    [InlineData(ProjectStatus.OnHold, "ir-inline-select-onhold")]
    [InlineData(ProjectStatus.Completed, "ir-inline-select-completed")]
    [InlineData(ProjectStatus.Cancelled, "ir-inline-select-cancelled")]
    public void StatusVariant_AppliesValueClass(ProjectStatus status, string expectedClass)
    {
        // Arrange & Act
        var cut = Render<IrInlineSelect<ProjectStatus>>(p => p
            .Add(x => x.Value, status)
            .Add(x => x.Variant, IrInlineSelectVariant.Status)
            .AddChildContent($@"<option value=""{status}"">{status}</option>"));

        // Assert
        cut.Find($"select.{expectedClass}").Should().NotBeNull();
    }

    [Theory]
    [InlineData(Priority.Urgent, "ir-inline-select-urgent")]
    [InlineData(Priority.High, "ir-inline-select-high")]
    [InlineData(Priority.Normal, "ir-inline-select-normal")]
    [InlineData(Priority.Low, "ir-inline-select-low")]
    public void PriorityVariant_AppliesValueClass(Priority priority, string expectedClass)
    {
        // Arrange & Act
        var cut = Render<IrInlineSelect<Priority>>(p => p
            .Add(x => x.Value, priority)
            .Add(x => x.Variant, IrInlineSelectVariant.Priority)
            .AddChildContent($@"<option value=""{priority}"">{priority}</option>"));

        // Assert
        cut.Find($"select.{expectedClass}").Should().NotBeNull();
    }
}
