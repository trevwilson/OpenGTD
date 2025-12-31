using Bunit;
using FluentAssertions;
using GTDApp.Shared;
using GTDApp.Web.Components.IR;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrSelect - styled select dropdown with two-way binding.
/// </summary>
public class IrSelectTests : ComponentTestBase
{
    #region Basic Rendering

    [Test]
    public void RendersSelect_WithChildOptions()
    {
        // Act
        var cut = Render<IrSelect<string>>(p => p
            .AddChildContent(@"
                <option value="""">All</option>
                <option value=""work"">Work</option>
                <option value=""home"">Home</option>
            "));

        // Assert
        cut.Find("select.ir-select").Should().NotBeNull();
        cut.FindAll("option").Should().HaveCount(3);
    }

    [Test]
    public void DisabledSelect_HasDisabledAttribute()
    {
        // Act
        var cut = Render<IrSelect<string>>(p => p
            .Add(x => x.Disabled, true));

        // Assert
        cut.Find("select").HasAttribute("disabled").Should().BeTrue();
    }

    #endregion

    #region String Value Binding

    [Test]
    public async Task StringSelect_FiresValueChanged()
    {
        // Arrange
        string? capturedValue = null;
        var cut = Render<IrSelect<string>>(p => p
            .Add(x => x.Value, "")
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, v => capturedValue = v))
            .AddChildContent(@"
                <option value="""">All</option>
                <option value=""work"">Work</option>
            "));

        // Act
        var select = cut.Find("select");
        await select.ChangeAsync(new ChangeEventArgs { Value = "work" });

        // Assert
        capturedValue.Should().Be("work");
    }

    [Test]
    public async Task StringSelect_EmptyValue_ReturnsNull()
    {
        // Arrange
        string? capturedValue = "initial";
        var cut = Render<IrSelect<string>>(p => p
            .Add(x => x.Value, "work")
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, v => capturedValue = v))
            .AddChildContent(@"
                <option value="""">All</option>
                <option value=""work"">Work</option>
            "));

        // Act
        var select = cut.Find("select");
        await select.ChangeAsync(new ChangeEventArgs { Value = "" });

        // Assert
        capturedValue.Should().BeNull();
    }

    #endregion

    #region Enum Value Binding

    [Test]
    public async Task EnumSelect_ParsesEnumValue()
    {
        // Arrange
        Priority? capturedValue = null;
        var cut = Render<IrSelect<Priority?>>(p => p
            .Add(x => x.Value, null)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<Priority?>(this, v => capturedValue = v))
            .AddChildContent(@"
                <option value="""">All</option>
                <option value=""High"">High</option>
                <option value=""Normal"">Normal</option>
                <option value=""Low"">Low</option>
            "));

        // Act
        var select = cut.Find("select");
        await select.ChangeAsync(new ChangeEventArgs { Value = "High" });

        // Assert
        capturedValue.Should().Be(Priority.High);
    }

    [Test]
    public async Task NullableEnumSelect_EmptyValue_ReturnsNull()
    {
        // Arrange
        Priority? capturedValue = Priority.High;
        var cut = Render<IrSelect<Priority?>>(p => p
            .Add(x => x.Value, Priority.High)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<Priority?>(this, v => capturedValue = v))
            .AddChildContent(@"
                <option value="""">All</option>
                <option value=""High"">High</option>
            "));

        // Act
        var select = cut.Find("select");
        await select.ChangeAsync(new ChangeEventArgs { Value = "" });

        // Assert
        capturedValue.Should().BeNull();
    }

    #endregion

    #region Int Value Binding

    [Test]
    public async Task IntSelect_ParsesIntValue()
    {
        // Arrange
        int? capturedValue = null;
        var cut = Render<IrSelect<int?>>(p => p
            .Add(x => x.Value, null)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<int?>(this, v => capturedValue = v))
            .AddChildContent(@"
                <option value="""">All</option>
                <option value=""1"">One</option>
                <option value=""42"">Forty-Two</option>
            "));

        // Act
        var select = cut.Find("select");
        await select.ChangeAsync(new ChangeEventArgs { Value = "42" });

        // Assert
        capturedValue.Should().Be(42);
    }

    [Test]
    public async Task NullableIntSelect_EmptyValue_ReturnsNull()
    {
        // Arrange
        int? capturedValue = 42;
        var cut = Render<IrSelect<int?>>(p => p
            .Add(x => x.Value, 42)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<int?>(this, v => capturedValue = v))
            .AddChildContent(@"
                <option value="""">All</option>
                <option value=""42"">Forty-Two</option>
            "));

        // Act
        var select = cut.Find("select");
        await select.ChangeAsync(new ChangeEventArgs { Value = "" });

        // Assert
        capturedValue.Should().BeNull();
    }

    #endregion
}
