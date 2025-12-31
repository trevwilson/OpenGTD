using Bunit;
using FluentAssertions;
using GTDApp.Features.Contexts;
using GTDApp.Features.Inbox;
using GTDApp.Features.Projects;
using GTDApp.Web.Components;
using Microsoft.AspNetCore.Components.Web;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for InboxAutocompleteInput - GTD syntax autocomplete with trigger characters.
/// </summary>
public class InboxAutocompleteInputTests : ComponentTestBase
{
    public InboxAutocompleteInputTests()
    {
        // Setup test data
        SetupTestData();
        SetupJSInteropForCursor();
    }

    private void SetupTestData()
    {
        var contexts = new List<ContextDto>
        {
            CreateContext(1, "Home", "🏠"),
            CreateContext(2, "Office", "🏢"),
            CreateContext(3, "Computer", "💻"),
            CreateContext(4, "Phone", "📱")
        };

        var projects = new List<ProjectDto>
        {
            CreateProject(1, "Website Redesign"),
            CreateProject(2, "Tax Filing"),
            CreateProject(3, "Kitchen Renovation")
        };

        MockContextService
            .Setup(x => x.GetActiveContextsAsync())
            .ReturnsAsync(contexts);

        MockProjectService
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(projects);
    }

    private void SetupJSInteropForCursor(int cursorPosition = -1)
    {
        // Mock cursor position - default to end of input
        JSInterop.Setup<int>("eval", args => args.Arguments.Count == 1 &&
            args.Arguments[0]?.ToString()?.Contains("selectionStart") == true)
            .SetResult(cursorPosition == -1 ? 100 : cursorPosition); // Large number = end of text
    }

    #region Basic Rendering

    [Test]
    public void RendersInput_WithPlaceholder()
    {
        // Act
        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Placeholder, "Quick capture..."));

        // Assert
        var input = cut.Find("input");
        input.GetAttribute("placeholder").Should().Be("Quick capture...");
    }

    [Test]
    public void RendersInput_Disabled()
    {
        // Act
        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Disabled, true));

        // Assert
        cut.Find("input").HasAttribute("disabled").Should().BeTrue();
    }

    [Test]
    public void DropdownHidden_ByDefault()
    {
        // Act
        var cut = Render<InboxAutocompleteInput>();

        // Assert
        cut.FindAll(".ir-autocomplete-dropdown").Should().BeEmpty();
    }

    [Test]
    public void RendersValue_WhenProvided()
    {
        // Act
        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Value, "Buy groceries"));

        // Assert
        cut.Find("input").GetAttribute("value").Should().Be("Buy groceries");
    }

    #endregion

    #region Value Binding

    [Test]
    public async Task ValueChanged_FiresOnInput()
    {
        // Arrange
        string? capturedValue = null;
        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Value, "")
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, v => capturedValue = v)));

        // Act
        var input = cut.Find("input");
        await input.InputAsync(new ChangeEventArgs { Value = "Test input" });

        // Assert
        capturedValue.Should().Be("Test input");
    }

    [Test]
    public async Task ParseResultChanged_FiresOnInput()
    {
        // Arrange
        ParseResult? capturedResult = null;
        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Value, "")
            .Add(x => x.ParseResultChanged, EventCallback.Factory.Create<ParseResult?>(this, r => capturedResult = r)));

        // Act
        var input = cut.Find("input");
        await input.InputAsync(new ChangeEventArgs { Value = "Buy milk @Home" });

        // Assert
        capturedResult.Should().NotBeNull();
        capturedResult!.CleanedTitle.Should().NotBeEmpty();
    }

    [Test]
    public async Task ParseResultChanged_NullForEmptyInput()
    {
        // Arrange
        ParseResult? capturedResult = new ParseResult("test", null, null, null, null, null, null, null);
        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Value, "something")
            .Add(x => x.ParseResultChanged, EventCallback.Factory.Create<ParseResult?>(this, r => capturedResult = r)));

        // Act
        var input = cut.Find("input");
        await input.InputAsync(new ChangeEventArgs { Value = "" });

        // Assert
        capturedResult.Should().BeNull();
    }

    #endregion

    #region OnEnter Callback

    [Test]
    public async Task OnEnter_FiresOnEnterKey_WhenDropdownClosed()
    {
        // Arrange
        var enterFired = false;
        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Value, "Test task")
            .Add(x => x.OnEnter, EventCallback.Factory.Create(this, () => enterFired = true)));

        // Act
        var wrapper = cut.Find(".ir-autocomplete-wrapper");
        await wrapper.KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });

        // Assert
        enterFired.Should().BeTrue();
    }

    #endregion

    #region Trigger Detection - Context (@)

    [Test]
    public async Task AtSymbol_ShowsContextDropdown()
    {
        // Arrange - set cursor to end of "@Ho"
        JSInterop.Setup<int>("eval", args => args.Arguments[0]?.ToString()?.Contains("selectionStart") == true)
            .SetResult(3);

        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Value, ""));

        // Act
        var input = cut.Find("input");
        await input.InputAsync(new ChangeEventArgs { Value = "@Ho" });

        // Assert - dropdown should show Home (matches "Ho")
        cut.FindAll(".ir-autocomplete-dropdown").Should().NotBeEmpty();
        cut.Markup.Should().Contain("Home");
        cut.Markup.Should().NotContain("Office"); // Doesn't start with "Ho"
    }

    [Test]
    public async Task AtSymbol_ShowsAllContexts_WhenNoFilter()
    {
        // Arrange
        JSInterop.Setup<int>("eval", args => args.Arguments[0]?.ToString()?.Contains("selectionStart") == true)
            .SetResult(1);

        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Value, ""));

        // Act
        var input = cut.Find("input");
        await input.InputAsync(new ChangeEventArgs { Value = "@" });

        // Assert - all contexts visible
        cut.Markup.Should().Contain("Home");
        cut.Markup.Should().Contain("Office");
        cut.Markup.Should().Contain("Computer");
        cut.Markup.Should().Contain("Phone");
    }

    #endregion

    #region Trigger Detection - Project (+/#)

    [Test]
    public async Task PlusSymbol_ShowsProjectDropdown()
    {
        // Arrange
        JSInterop.Setup<int>("eval", args => args.Arguments[0]?.ToString()?.Contains("selectionStart") == true)
            .SetResult(4);

        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Value, ""));

        // Act
        var input = cut.Find("input");
        await input.InputAsync(new ChangeEventArgs { Value = "+tax" });

        // Assert
        cut.FindAll(".ir-autocomplete-dropdown").Should().NotBeEmpty();
        cut.Markup.Should().Contain("Tax Filing");
    }

    [Test]
    public async Task HashSymbol_ShowsProjectDropdown()
    {
        // Arrange - cursor at end of "#web" (4 characters)
        JSInterop.Setup<int>("eval", args => args.Arguments[0]?.ToString()?.Contains("selectionStart") == true)
            .SetResult(4);

        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Value, ""));

        // Act
        var input = cut.Find("input");
        await input.InputAsync(new ChangeEventArgs { Value = "#web" });

        // Assert
        cut.Markup.Should().Contain("Website Redesign");
    }

    [Test]
    public async Task Project_ShowsCreateNewOption_WithPrefix()
    {
        // Arrange
        JSInterop.Setup<int>("eval", args => args.Arguments[0]?.ToString()?.Contains("selectionStart") == true)
            .SetResult(8);

        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Value, ""));

        // Act
        var input = cut.Find("input");
        await input.InputAsync(new ChangeEventArgs { Value = "+newproj" });

        // Assert - should show "Create new project" option
        cut.Markup.Should().Contain("Create \"newproj\"");
    }

    #endregion

    #region Trigger Detection - Destination (~)

    [Test]
    public async Task TildeSymbol_ShowsDestinationDropdown()
    {
        // Arrange
        JSInterop.Setup<int>("eval", args => args.Arguments[0]?.ToString()?.Contains("selectionStart") == true)
            .SetResult(5);

        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Value, ""));

        // Act
        var input = cut.Find("input");
        await input.InputAsync(new ChangeEventArgs { Value = "~some" });

        // Assert
        cut.Markup.Should().Contain("Someday/Maybe");
    }

    [Test]
    public async Task TildeRef_ShowsReferenceOption()
    {
        // Arrange
        JSInterop.Setup<int>("eval", args => args.Arguments[0]?.ToString()?.Contains("selectionStart") == true)
            .SetResult(4);

        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Value, ""));

        // Act
        var input = cut.Find("input");
        await input.InputAsync(new ChangeEventArgs { Value = "~ref" });

        // Assert
        cut.Markup.Should().Contain("Reference");
    }

    #endregion

    #region Trigger Detection - Priority (!)

    [Test]
    public async Task ExclamationSymbol_ShowsPriorityDropdown()
    {
        // Arrange
        JSInterop.Setup<int>("eval", args => args.Arguments[0]?.ToString()?.Contains("selectionStart") == true)
            .SetResult(3);

        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Value, ""));

        // Act
        var input = cut.Find("input");
        await input.InputAsync(new ChangeEventArgs { Value = "!hi" });

        // Assert
        cut.Markup.Should().Contain("High");
    }

    [Test]
    public async Task Priority_ShowsAllPriorities_WhenNoFilter()
    {
        // Arrange
        JSInterop.Setup<int>("eval", args => args.Arguments[0]?.ToString()?.Contains("selectionStart") == true)
            .SetResult(1);

        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Value, ""));

        // Act
        var input = cut.Find("input");
        await input.InputAsync(new ChangeEventArgs { Value = "!" });

        // Assert
        cut.Markup.Should().Contain("Urgent");
        cut.Markup.Should().Contain("High");
        cut.Markup.Should().Contain("Normal");
        cut.Markup.Should().Contain("Low");
    }

    #endregion

    #region Trigger Position

    [Test]
    public async Task Trigger_OnlyWorksAtWordBoundary()
    {
        // Arrange - cursor at end of "email@test" - @ not at word boundary
        JSInterop.Setup<int>("eval", args => args.Arguments[0]?.ToString()?.Contains("selectionStart") == true)
            .SetResult(10);

        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Value, ""));

        // Act
        var input = cut.Find("input");
        await input.InputAsync(new ChangeEventArgs { Value = "email@test" });

        // Assert - should NOT show dropdown (@ not at word boundary)
        cut.FindAll(".ir-autocomplete-dropdown").Should().BeEmpty();
    }

    [Test]
    public async Task Trigger_WorksAfterSpace()
    {
        // Arrange - cursor at "Task @Ho"
        JSInterop.Setup<int>("eval", args => args.Arguments[0]?.ToString()?.Contains("selectionStart") == true)
            .SetResult(8);

        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Value, ""));

        // Act
        var input = cut.Find("input");
        await input.InputAsync(new ChangeEventArgs { Value = "Task @Ho" });

        // Assert
        cut.FindAll(".ir-autocomplete-dropdown").Should().NotBeEmpty();
        cut.Markup.Should().Contain("Home");
    }

    #endregion

    #region Keyboard Navigation

    [Test]
    public async Task ArrowDown_HighlightsNextOption()
    {
        // Arrange - show context dropdown
        JSInterop.Setup<int>("eval", args => args.Arguments[0]?.ToString()?.Contains("selectionStart") == true)
            .SetResult(1);

        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Value, ""));

        var input = cut.Find("input");
        await input.InputAsync(new ChangeEventArgs { Value = "@" });

        // Verify dropdown is open
        cut.FindAll(".ir-autocomplete-dropdown").Should().NotBeEmpty();

        // Act - press ArrowDown
        var wrapper = cut.Find(".ir-autocomplete-wrapper");
        await wrapper.KeyDownAsync(new KeyboardEventArgs { Key = "ArrowDown" });

        // Assert - second item should be highlighted
        var items = cut.FindAll(".ir-autocomplete-item");
        items[1].ClassList.Should().Contain("ir-autocomplete-item-selected");
    }

    [Test]
    public async Task Escape_ClosesDropdown()
    {
        // Arrange - show dropdown
        JSInterop.Setup<int>("eval", args => args.Arguments[0]?.ToString()?.Contains("selectionStart") == true)
            .SetResult(1);

        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Value, ""));

        var input = cut.Find("input");
        await input.InputAsync(new ChangeEventArgs { Value = "@" });

        cut.FindAll(".ir-autocomplete-dropdown").Should().NotBeEmpty();

        // Act
        var wrapper = cut.Find(".ir-autocomplete-wrapper");
        await wrapper.KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });

        // Assert
        cut.FindAll(".ir-autocomplete-dropdown").Should().BeEmpty();
    }

    #endregion

    #region Dropdown Display

    [Test]
    public async Task DropdownItems_ShowIcons_WhenPresent()
    {
        // Arrange
        JSInterop.Setup<int>("eval", args => args.Arguments[0]?.ToString()?.Contains("selectionStart") == true)
            .SetResult(1);

        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Value, ""));

        // Act
        var input = cut.Find("input");
        await input.InputAsync(new ChangeEventArgs { Value = "@" });

        // Assert - context icons should be visible
        cut.Markup.Should().Contain("🏠");
        cut.Markup.Should().Contain("🏢");
    }

    [Test]
    public async Task DropdownItems_ShowHints_WhenPresent()
    {
        // Arrange
        JSInterop.Setup<int>("eval", args => args.Arguments[0]?.ToString()?.Contains("selectionStart") == true)
            .SetResult(1);

        var cut = Render<InboxAutocompleteInput>(p => p
            .Add(x => x.Value, ""));

        // Act
        var input = cut.Find("input");
        await input.InputAsync(new ChangeEventArgs { Value = "!" });

        // Assert - priority hints should be visible (!1, !2, etc.)
        cut.Markup.Should().Contain("!4"); // Urgent hint
        cut.Markup.Should().Contain("!1"); // Low hint
    }

    #endregion
}
