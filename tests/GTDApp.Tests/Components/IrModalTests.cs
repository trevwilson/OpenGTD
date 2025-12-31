using Bunit;
using FluentAssertions;
using GTDApp.Web.Components.IR;

namespace GTDApp.Tests.Components;

public class IrModalTests : ComponentTestBase
{
    [Test]
    public void NotRendered_WhenShowIsFalse()
    {
        // Act
        var cut = Render<IrModal>(p => p
            .Add(x => x.Show, false)
            .Add(x => x.Title, "Test Modal"));

        // Assert - Should render nothing
        cut.Markup.Should().BeEmpty();
    }

    [Test]
    public void Rendered_WhenShowIsTrue()
    {
        // Act
        var cut = Render<IrModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.Title, "Test Modal"));

        // Assert - Should render modal structure
        cut.Markup.Should().Contain("ir-modal-backdrop");
        cut.Find("[role='dialog']").Should().NotBeNull();
    }

    [Test]
    public void DisplaysTitle_InHeader()
    {
        // Act
        var cut = Render<IrModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.Title, "My Modal Title"));

        // Assert
        var title = cut.Find(".ir-modal-title");
        title.TextContent.Should().Be("My Modal Title");
    }

    [Test]
    public void DisplaysChildContent_InBody()
    {
        // Act
        var cut = Render<IrModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.Title, "Test")
            .AddChildContent("<p>Body content here</p>"));

        // Assert
        var body = cut.Find(".ir-modal-body");
        body.InnerHtml.Should().Contain("Body content here");
    }

    [Test]
    public void DisplaysFooterContent_WhenProvided()
    {
        // Act
        var cut = Render<IrModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.Title, "Test")
            .Add(x => x.FooterContent, "<button>Save</button>"));

        // Assert
        var footer = cut.Find(".ir-modal-footer");
        footer.InnerHtml.Should().Contain("Save");
    }

    [Test]
    public void HidesFooter_WhenFooterContentIsNull()
    {
        // Act
        var cut = Render<IrModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.Title, "Test"));

        // Assert - No footer element
        cut.FindAll(".ir-modal-footer").Should().BeEmpty();
    }

    [Test]
    public async Task CloseButton_InvokesOnClose()
    {
        // Arrange
        var closeCalled = false;

        var cut = Render<IrModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.Title, "Test")
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => closeCalled = true)));

        // Act
        var closeButton = cut.Find(".ir-modal-close");
        await closeButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert
        closeCalled.Should().BeTrue();
    }

    [Test]
    public async Task BackdropClick_InvokesOnClose_WhenCloseOnBackdropClickIsTrue()
    {
        // Arrange
        var closeCalled = false;

        var cut = Render<IrModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.Title, "Test")
            .Add(x => x.CloseOnBackdropClick, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => closeCalled = true)));

        // Act - Click on the backdrop
        var backdrop = cut.Find(".ir-modal-backdrop");
        await backdrop.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert
        closeCalled.Should().BeTrue();
    }

    [Test]
    public async Task BackdropClick_DoesNotInvokeOnClose_WhenCloseOnBackdropClickIsFalse()
    {
        // Arrange
        var closeCalled = false;

        var cut = Render<IrModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.Title, "Test")
            .Add(x => x.CloseOnBackdropClick, false)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => closeCalled = true)));

        // Act - Click on the backdrop
        var backdrop = cut.Find(".ir-modal-backdrop");
        await backdrop.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert
        closeCalled.Should().BeFalse();
    }

    [Test]
    public void AppliesLargeClass_WhenSizeIsLarge()
    {
        // Act
        var cut = Render<IrModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.Title, "Test")
            .Add(x => x.Size, IrModalSize.Large));

        // Assert
        var modal = cut.Find(".ir-modal");
        modal.ClassList.Should().Contain("ir-modal-lg");
    }

    [Test]
    public void NoSizeClass_WhenSizeIsDefault()
    {
        // Act
        var cut = Render<IrModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.Title, "Test")
            .Add(x => x.Size, IrModalSize.Default));

        // Assert
        var modal = cut.Find(".ir-modal");
        modal.ClassList.Should().NotContain("ir-modal-lg");
    }

    [Test]
    public void HasCorrectAccessibilityAttributes()
    {
        // Act
        var cut = Render<IrModal>(p => p
            .Add(x => x.Show, true)
            .Add(x => x.Title, "Accessible Modal"));

        // Assert
        var dialog = cut.Find("[role='dialog']");
        dialog.GetAttribute("aria-modal").Should().Be("true");
        dialog.GetAttribute("aria-labelledby").Should().Be("modal-title");

        var closeButton = cut.Find(".ir-modal-close");
        closeButton.GetAttribute("aria-label").Should().Be("Close");
    }
}
