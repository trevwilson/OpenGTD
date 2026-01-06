using Bunit;
using GTDApp.Shared;
using GTDApp.Web.Components.IR;
using Microsoft.AspNetCore.Components.Web;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrCard - task/item card with priority indicator, title, description, and actions.
/// </summary>
public class IrCardTests : ComponentTestBase
{
    [Test]
    public void RendersCard_WithTitle()
    {
        // Act
        var cut = Render<IrCard>(p => p
            .Add(x => x.Title, "Review quarterly goals"));

        // Assert
        var card = cut.Find("div.ir-card");
        card.Should().NotBeNull();
        cut.Find(".ir-card-title").TextContent.Should().Be("Review quarterly goals");
    }

    [Test]
    public void RendersDescription_WhenProvided()
    {
        // Act
        var cut = Render<IrCard>(p => p
            .Add(x => x.Title, "Task")
            .Add(x => x.Description, "Task description here"));

        // Assert
        cut.Find(".ir-card-desc").TextContent.Should().Be("Task description here");
    }

    [Test]
    public void OmitsDescription_WhenNull()
    {
        // Act
        var cut = Render<IrCard>(p => p
            .Add(x => x.Title, "Task"));

        // Assert
        cut.FindAll(".ir-card-desc").Should().BeEmpty();
    }

    [Test]
    [Arguments(Priority.Low, "priority-low")]
    [Arguments(Priority.Normal, "priority-normal")]
    [Arguments(Priority.High, "priority-high")]
    [Arguments(Priority.Urgent, "priority-urgent")]
    public void PriorityParameter_AppliesCorrectClass(Priority priority, string expectedClass)
    {
        // Act
        var cut = Render<IrCard>(p => p
            .Add(x => x.Title, "Task")
            .Add(x => x.Priority, priority));

        // Assert
        cut.Find(".ir-card").ClassList.Should().Contain(expectedClass);
    }

    [Test]
    public void PriorityNone_HasNoAccentClass()
    {
        // Act
        var cut = Render<IrCard>(p => p
            .Add(x => x.Title, "Task")
            .Add(x => x.Priority, Priority.None));

        // Assert - should not have any priority class
        var classList = cut.Find(".ir-card").ClassList;
        classList.Should().NotContain("priority-low");
        classList.Should().NotContain("priority-normal");
        classList.Should().NotContain("priority-high");
        classList.Should().NotContain("priority-urgent");
    }

    [Test]
    public void RendersBadgeText_WhenProvided()
    {
        // Act
        var cut = Render<IrCard>(p => p
            .Add(x => x.Title, "Task")
            .Add(x => x.BadgeText, "2 min"));

        // Assert
        cut.Find(".ir-badge").TextContent.Should().Be("2 min");
    }

    [Test]
    public void RendersTags_WhenProvided()
    {
        // Act
        var cut = Render<IrCard>(p => p
            .Add(x => x.Title, "Task")
            .Add(x => x.Tags, b => b.AddMarkupContent(0, "<span class='test-tag'>@work</span>")));

        // Assert
        cut.Find(".ir-card-tags .test-tag").TextContent.Should().Be("@work");
    }

    [Test]
    public void RendersActions_WhenProvided()
    {
        // Act
        var cut = Render<IrCard>(p => p
            .Add(x => x.Title, "Task")
            .Add(x => x.Actions, b => b.AddMarkupContent(0, "<button class='custom-action'>Edit</button>")));

        // Assert
        cut.Find(".ir-card-actions .custom-action").TextContent.Should().Be("Edit");
    }

    [Test]
    public async Task OnComplete_RendersDefaultCompleteButton()
    {
        // Arrange
        var completed = false;
        var cut = Render<IrCard>(p => p
            .Add(x => x.Title, "Task")
            .Add(x => x.Tags, b => b.AddMarkupContent(0, "<span>tag</span>")) // Tags needed to render footer
            .Add(x => x.OnComplete, EventCallback.Factory.Create(this, () => completed = true)));

        // Act
        await cut.Find(".ir-complete").ClickAsync(new());

        // Assert
        completed.Should().BeTrue();
    }

    [Test]
    public async Task OnClick_MakesCardClickable()
    {
        // Arrange
        var clicked = false;
        var cut = Render<IrCard>(p => p
            .Add(x => x.Title, "Task")
            .Add(x => x.OnClick, EventCallback.Factory.Create(this, () => clicked = true)));

        // Assert - card should have clickable class
        cut.Find(".ir-card").ClassList.Should().Contain("ir-card-clickable");

        // Act
        await cut.Find(".ir-card").ClickAsync(new());

        // Assert
        clicked.Should().BeTrue();
    }

    [Test]
    public void NoOnClick_CardNotClickable()
    {
        // Act
        var cut = Render<IrCard>(p => p
            .Add(x => x.Title, "Task"));

        // Assert
        cut.Find(".ir-card").ClassList.Should().NotContain("ir-card-clickable");
    }

    [Test]
    public async Task EnterKey_TriggersOnClick()
    {
        // Arrange
        var clicked = false;
        var cut = Render<IrCard>(p => p
            .Add(x => x.Title, "Task")
            .Add(x => x.OnClick, EventCallback.Factory.Create(this, () => clicked = true)));

        // Act
        await cut.Find(".ir-card").KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });

        // Assert
        clicked.Should().BeTrue();
    }

    [Test]
    public async Task SpaceKey_TriggersOnClick()
    {
        // Arrange
        var clicked = false;
        var cut = Render<IrCard>(p => p
            .Add(x => x.Title, "Task")
            .Add(x => x.OnClick, EventCallback.Factory.Create(this, () => clicked = true)));

        // Act
        await cut.Find(".ir-card").KeyDownAsync(new KeyboardEventArgs { Key = " " });

        // Assert
        clicked.Should().BeTrue();
    }

    [Test]
    public void RendersHeaderBadges_WhenProvided()
    {
        // Act
        var cut = Render<IrCard>(p => p
            .Add(x => x.Title, "Task")
            .Add(x => x.HeaderBadges, b => b.AddMarkupContent(0, "<span class='custom-badge'>New</span>")));

        // Assert
        cut.Find(".ir-card-header-badges .custom-badge").TextContent.Should().Be("New");
    }

    [Test]
    public void Card_HasTabIndex()
    {
        // Act
        var cut = Render<IrCard>(p => p
            .Add(x => x.Title, "Task"));

        // Assert
        cut.Find(".ir-card").GetAttribute("tabindex").Should().Be("0");
    }
}
