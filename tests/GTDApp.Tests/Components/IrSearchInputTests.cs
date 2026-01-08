using Bunit;
using GTDApp.Web.Components.IR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace GTDApp.Tests.Components;

public class IrSearchInputTests : ComponentTestBase
{
    [Test]
    public void IrSearchInput_RendersWithPlaceholder()
    {
        // Act
        var cut = Render<IrSearchInput>(p => p
            .Add(x => x.Placeholder, "Search tasks..."));

        // Assert
        var input = cut.Find("input");
        input.GetAttribute("placeholder").Should().Be("Search tasks...");
    }

    [Test]
    public void IrSearchInput_RendersSearchIcon()
    {
        // Act
        var cut = Render<IrSearchInput>();

        // Assert
        cut.Find(".ir-search-icon").Should().NotBeNull();
    }

    [Test]
    public void IrSearchInput_ClearButtonHidden_WhenEmpty()
    {
        // Act
        var cut = Render<IrSearchInput>();

        // Assert
        cut.FindAll(".ir-search-clear").Should().BeEmpty();
    }

    [Test]
    public void IrSearchInput_ClearButtonVisible_WhenHasText()
    {
        // Arrange
        var cut = Render<IrSearchInput>(p => p
            .Add(x => x.Value, "search text"));

        // Assert
        cut.Find(".ir-search-clear").Should().NotBeNull();
    }

    [Test]
    public async Task IrSearchInput_ClearButton_ClearsTextAndInvokesCallback()
    {
        // Arrange
        string? capturedValue = "initial";
        var cut = Render<IrSearchInput>(p => p
            .Add(x => x.Value, "search text")
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, v => capturedValue = v)));

        // Act
        await cut.Find(".ir-search-clear").ClickAsync(new MouseEventArgs());

        // Assert
        capturedValue.Should().Be(string.Empty);
    }

    [Test]
    public async Task IrSearchInput_EscapeKey_ClearsText()
    {
        // Arrange
        string? capturedValue = "initial";
        var cut = Render<IrSearchInput>(p => p
            .Add(x => x.Value, "search text")
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, v => capturedValue = v)));

        // Act
        await cut.Find("input").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });

        // Assert
        capturedValue.Should().Be(string.Empty);
    }

    [Test]
    public async Task IrSearchInput_Input_InvokesValueChangedAfterDebounce()
    {
        // Arrange
        string? capturedValue = null;
        var cut = Render<IrSearchInput>(p => p
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, v => capturedValue = v)));

        // Act
        await cut.Find("input").InputAsync(new ChangeEventArgs { Value = "test" });

        // Wait for debounce using polling (more reliable than fixed delay under CPU load)
        var timeout = DateTime.UtcNow.AddSeconds(2);
        while (capturedValue == null && DateTime.UtcNow < timeout)
        {
            await Task.Delay(10);
        }

        // Assert
        capturedValue.Should().Be("test");
    }

    [Test]
    public void IrSearchInput_DefaultPlaceholder()
    {
        // Act
        var cut = Render<IrSearchInput>();

        // Assert
        var input = cut.Find("input");
        input.GetAttribute("placeholder").Should().Be("Search...");
    }

    [Test]
    public void IrSearchInput_SyncsExternalValueChange()
    {
        // Arrange & Act - render with a specific value
        var cut = Render<IrSearchInput>(p => p
            .Add(x => x.Value, "external value"));

        // Assert - input should display the bound value
        var input = cut.Find("input");
        input.GetAttribute("value").Should().Be("external value");
    }

    [Test]
    public void IrSearchInput_HasCorrectCssClasses()
    {
        // Act
        var cut = Render<IrSearchInput>();

        // Assert
        cut.Find(".ir-filter-group.ir-search-input").Should().NotBeNull();
        cut.Find(".ir-search-input-wrapper").Should().NotBeNull();
        cut.Find("input.ir-input.ir-search-field").Should().NotBeNull();
    }
}
