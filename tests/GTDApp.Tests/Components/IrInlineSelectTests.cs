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
