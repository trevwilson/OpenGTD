using Bunit;
using GTDApp.Web.Components.IR;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrButton - styled button with variants and sizes.
/// </summary>
public class IrButtonTests : ComponentTestBase
{
    [Test]
    public void RendersButton_WithChildContent()
    {
        // Act
        var cut = Render<IrButton>(p => p
            .AddChildContent("Save"));

        // Assert
        var button = cut.Find("button");
        button.Should().NotBeNull();
        button.TextContent.Should().Contain("Save");
    }

    [Test]
    public void DefaultVariant_IsPrimary()
    {
        // Act
        var cut = Render<IrButton>(p => p
            .AddChildContent("Test"));

        // Assert
        cut.Find("button").ClassList.Should().Contain("ir-btn-primary");
    }

    [Test]
    [Arguments(IrButtonVariant.Primary, "ir-btn-primary")]
    [Arguments(IrButtonVariant.Secondary, "ir-btn-secondary")]
    [Arguments(IrButtonVariant.Danger, "ir-btn-danger")]
    [Arguments(IrButtonVariant.Warning, "ir-btn-warning")]
    [Arguments(IrButtonVariant.Ghost, "ir-btn-ghost")]
    [Arguments(IrButtonVariant.Success, "ir-btn-success")]
    [Arguments(IrButtonVariant.Info, "ir-btn-info")]
    public void VariantParameter_AppliesCorrectClass(IrButtonVariant variant, string expectedClass)
    {
        // Act
        var cut = Render<IrButton>(p => p
            .Add(x => x.Variant, variant)
            .AddChildContent("Test"));

        // Assert
        cut.Find("button").ClassList.Should().Contain(expectedClass);
    }

    [Test]
    public void SmallSize_AppliesSmallClass()
    {
        // Act
        var cut = Render<IrButton>(p => p
            .Add(x => x.Size, IrButtonSize.Small)
            .AddChildContent("Test"));

        // Assert
        cut.Find("button").ClassList.Should().Contain("ir-btn-sm");
    }

    [Test]
    public void NormalSize_HasNoSizeClass()
    {
        // Act
        var cut = Render<IrButton>(p => p
            .Add(x => x.Size, IrButtonSize.Normal)
            .AddChildContent("Test"));

        // Assert
        cut.Find("button").ClassList.Should().NotContain("ir-btn-sm");
    }

    [Test]
    public void IsIcon_AppliesIconClass()
    {
        // Act
        var cut = Render<IrButton>(p => p
            .Add(x => x.IsIcon, true)
            .AddChildContent("X"));

        // Assert
        cut.Find("button").ClassList.Should().Contain("ir-btn-icon");
    }

    [Test]
    public void Disabled_SetsDisabledAttribute()
    {
        // Act
        var cut = Render<IrButton>(p => p
            .Add(x => x.Disabled, true)
            .AddChildContent("Disabled"));

        // Assert
        cut.Find("button").HasAttribute("disabled").Should().BeTrue();
    }

    [Test]
    public void DefaultType_IsButton()
    {
        // Act
        var cut = Render<IrButton>(p => p
            .AddChildContent("Test"));

        // Assert
        cut.Find("button").GetAttribute("type").Should().Be("button");
    }

    [Test]
    public void SubmitType_SetsTypeAttribute()
    {
        // Act
        var cut = Render<IrButton>(p => p
            .Add(x => x.Type, "submit")
            .AddChildContent("Submit"));

        // Assert
        cut.Find("button").GetAttribute("type").Should().Be("submit");
    }

    [Test]
    public async Task OnClick_FiresCallback()
    {
        // Arrange
        var clicked = false;
        var cut = Render<IrButton>(p => p
            .Add(x => x.OnClick, EventCallback.Factory.Create(this, () => clicked = true))
            .AddChildContent("Click me"));

        // Act
        await cut.Find("button").ClickAsync(new());

        // Assert
        clicked.Should().BeTrue();
    }

    [Test]
    public void CombinesMultipleClasses()
    {
        // Act
        var cut = Render<IrButton>(p => p
            .Add(x => x.Variant, IrButtonVariant.Danger)
            .Add(x => x.Size, IrButtonSize.Small)
            .Add(x => x.IsIcon, true)
            .AddChildContent("X"));

        // Assert
        var classList = cut.Find("button").ClassList;
        classList.Should().Contain("ir-btn");
        classList.Should().Contain("ir-btn-danger");
        classList.Should().Contain("ir-btn-sm");
        classList.Should().Contain("ir-btn-icon");
    }
}
