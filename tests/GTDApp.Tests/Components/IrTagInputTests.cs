using Bunit;
using GTDApp.Features.Reference;
using GTDApp.Web.Components.IR;
using Microsoft.AspNetCore.Components.Web;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrTagInput - token/chip input for tags with autocomplete.
/// </summary>
public class IrTagInputTests : ComponentTestBase
{
    private static List<TagDto> CreateSampleTags() => new()
    {
        new TagDto { Id = 1, Name = "recipes", ReferenceCount = 5 },
        new TagDto { Id = 2, Name = "cooking", ReferenceCount = 3 },
        new TagDto { Id = 3, Name = "italian", ReferenceCount = 2 },
        new TagDto { Id = 4, Name = "cookbook", ReferenceCount = 1 }
    };

    [Test]
    public void RendersEmptyState_WithPlaceholder()
    {
        // Act
        var cut = Render<IrTagInput>(p => p
            .Add(x => x.Value, new List<string>())
            .Add(x => x.AvailableTags, new List<TagDto>())
            .Add(x => x.Placeholder, "Add tags..."));

        // Assert
        var input = cut.Find("input.ir-tag-input-field");
        input.GetAttribute("placeholder").Should().Be("Add tags...");
        cut.FindAll(".ir-tag-input-chip").Should().BeEmpty();
    }

    [Test]
    public void RendersExistingTags_AsChips()
    {
        // Arrange
        var tags = new List<string> { "recipes", "cooking" };

        // Act
        var cut = Render<IrTagInput>(p => p
            .Add(x => x.Value, tags)
            .Add(x => x.AvailableTags, CreateSampleTags()));

        // Assert
        var chips = cut.FindAll(".ir-tag-input-chip");
        chips.Should().HaveCount(2);
        chips[0].TextContent.Should().Contain("recipes");
        chips[1].TextContent.Should().Contain("cooking");
    }

    [Test]
    public void HidesPlaceholder_WhenTagsExist()
    {
        // Arrange
        var tags = new List<string> { "recipes" };

        // Act
        var cut = Render<IrTagInput>(p => p
            .Add(x => x.Value, tags)
            .Add(x => x.AvailableTags, CreateSampleTags())
            .Add(x => x.Placeholder, "Add tags..."));

        // Assert
        var input = cut.Find("input.ir-tag-input-field");
        input.GetAttribute("placeholder").Should().BeEmpty();
    }

    [Test]
    public async Task TypingInInput_ShowsDropdownWithFilteredSuggestions()
    {
        // Arrange
        var tags = new List<string>();
        var cut = Render<IrTagInput>(p => p
            .Add(x => x.Value, tags)
            .Add(x => x.AvailableTags, CreateSampleTags()));

        // Act - focus and type
        var input = cut.Find("input.ir-tag-input-field");
        await input.FocusAsync(new FocusEventArgs());
        await input.InputAsync(new ChangeEventArgs { Value = "cook" });

        // Assert - dropdown should show filtered options
        var dropdown = cut.Find(".ir-tag-input-dropdown");
        dropdown.Should().NotBeNull();

        var options = cut.FindAll(".ir-tag-input-option-name");
        options.Should().HaveCountGreaterOrEqualTo(1);
        options.Any(o => o.TextContent.Contains("cooking")).Should().BeTrue();
    }

    [Test]
    public async Task PressingEnter_AddsHighlightedTag()
    {
        // Arrange
        var tags = new List<string>();
        var valueChanged = false;
        List<string>? newValue = null;

        var cut = Render<IrTagInput>(p => p
            .Add(x => x.Value, tags)
            .Add(x => x.AvailableTags, CreateSampleTags())
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<List<string>>(this, v =>
            {
                valueChanged = true;
                newValue = v;
            })));

        // Act - focus, type, and press enter
        var input = cut.Find("input.ir-tag-input-field");
        await input.FocusAsync(new FocusEventArgs());
        await input.InputAsync(new ChangeEventArgs { Value = "recipes" });
        await input.KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });

        // Assert
        valueChanged.Should().BeTrue();
        newValue.Should().Contain("recipes");
    }

    [Test]
    public async Task PressingEnter_ClearsInputText()
    {
        // Arrange
        var tags = new List<string>();
        var cut = Render<IrTagInput>(p => p
            .Add(x => x.Value, tags)
            .Add(x => x.AvailableTags, CreateSampleTags())
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<List<string>>(this, _ => { })));

        // Act
        var input = cut.Find("input.ir-tag-input-field");
        await input.FocusAsync(new FocusEventArgs());
        await input.InputAsync(new ChangeEventArgs { Value = "recipes" });
        await input.KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });

        // Assert - input should be cleared
        cut.Find("input.ir-tag-input-field").GetAttribute("value").Should().BeEmpty();
    }

    [Test]
    public async Task ClickingRemoveButton_RemovesTag()
    {
        // Arrange
        var tags = new List<string> { "recipes", "cooking" };
        var valueChanged = false;
        List<string>? newValue = null;

        var cut = Render<IrTagInput>(p => p
            .Add(x => x.Value, tags)
            .Add(x => x.AvailableTags, CreateSampleTags())
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<List<string>>(this, v =>
            {
                valueChanged = true;
                newValue = v;
            })));

        // Act - click remove button on first chip
        var removeButton = cut.Find(".ir-tag-input-chip-remove");
        await removeButton.ClickAsync(new MouseEventArgs());

        // Assert
        valueChanged.Should().BeTrue();
        newValue.Should().NotContain("recipes");
        newValue.Should().Contain("cooking");
    }

    [Test]
    public async Task PressingBackspace_WhenInputEmpty_RemovesLastTag()
    {
        // Arrange
        var tags = new List<string> { "recipes", "cooking" };
        var valueChanged = false;
        List<string>? newValue = null;

        var cut = Render<IrTagInput>(p => p
            .Add(x => x.Value, tags)
            .Add(x => x.AvailableTags, CreateSampleTags())
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<List<string>>(this, v =>
            {
                valueChanged = true;
                newValue = v;
            })));

        // Act - press backspace with empty input
        var input = cut.Find("input.ir-tag-input-field");
        await input.KeyDownAsync(new KeyboardEventArgs { Key = "Backspace" });

        // Assert - last tag should be removed
        valueChanged.Should().BeTrue();
        newValue.Should().Contain("recipes");
        newValue.Should().NotContain("cooking");
    }

    [Test]
    public async Task DuplicateTag_IsNotAdded()
    {
        // Arrange
        var tags = new List<string> { "recipes" };
        var valueChanged = false;

        var cut = Render<IrTagInput>(p => p
            .Add(x => x.Value, tags)
            .Add(x => x.AvailableTags, CreateSampleTags())
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<List<string>>(this, _ =>
            {
                valueChanged = true;
            })));

        // Act - try to add duplicate
        var input = cut.Find("input.ir-tag-input-field");
        await input.FocusAsync(new FocusEventArgs());
        await input.InputAsync(new ChangeEventArgs { Value = "recipes" });
        await input.KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });

        // Assert - should not trigger change since it's a duplicate
        valueChanged.Should().BeFalse();
    }

    [Test]
    public async Task CaseInsensitiveDuplicate_IsNotAdded()
    {
        // Arrange
        var tags = new List<string> { "recipes" };
        var valueChanged = false;

        var cut = Render<IrTagInput>(p => p
            .Add(x => x.Value, tags)
            .Add(x => x.AvailableTags, CreateSampleTags())
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<List<string>>(this, _ =>
            {
                valueChanged = true;
            })));

        // Act - try to add case-different duplicate
        var input = cut.Find("input.ir-tag-input-field");
        await input.FocusAsync(new FocusEventArgs());
        await input.InputAsync(new ChangeEventArgs { Value = "RECIPES" });
        await input.KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });

        // Assert
        valueChanged.Should().BeFalse();
    }

    [Test]
    public async Task CreateOption_ShownWhenNoExactMatch()
    {
        // Arrange
        var tags = new List<string>();
        var cut = Render<IrTagInput>(p => p
            .Add(x => x.Value, tags)
            .Add(x => x.AvailableTags, CreateSampleTags()));

        // Act - type a new tag that doesn't exist
        var input = cut.Find("input.ir-tag-input-field");
        await input.FocusAsync(new FocusEventArgs());
        await input.InputAsync(new ChangeEventArgs { Value = "newtag" });

        // Assert - should show "Create" option
        var createOption = cut.Find(".ir-tag-input-option-create");
        createOption.Should().NotBeNull();
        createOption.TextContent.Should().Contain("Create");
        createOption.TextContent.Should().Contain("newtag");
    }

    [Test]
    public async Task CreateOption_NotShownWhenExactMatchExists()
    {
        // Arrange
        var tags = new List<string>();
        var cut = Render<IrTagInput>(p => p
            .Add(x => x.Value, tags)
            .Add(x => x.AvailableTags, CreateSampleTags()));

        // Act - type exact existing tag
        var input = cut.Find("input.ir-tag-input-field");
        await input.FocusAsync(new FocusEventArgs());
        await input.InputAsync(new ChangeEventArgs { Value = "recipes" });

        // Assert - should not show "Create" option
        var createOptions = cut.FindAll(".ir-tag-input-option-create");
        createOptions.Should().BeEmpty();
    }

    [Test]
    public async Task PressingEscape_ClearsInputAndClosesDropdown()
    {
        // Arrange
        var tags = new List<string>();
        var cut = Render<IrTagInput>(p => p
            .Add(x => x.Value, tags)
            .Add(x => x.AvailableTags, CreateSampleTags()));

        // Act - open dropdown and type
        var input = cut.Find("input.ir-tag-input-field");
        await input.FocusAsync(new FocusEventArgs());
        await input.InputAsync(new ChangeEventArgs { Value = "cook" });

        // Verify dropdown is open
        cut.FindAll(".ir-tag-input-dropdown").Should().NotBeEmpty();

        // Press escape
        await input.KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });

        // Assert - dropdown should be closed and input cleared
        cut.FindAll(".ir-tag-input-dropdown").Should().BeEmpty();
    }

    [Test]
    public async Task ArrowKeys_NavigateSuggestions()
    {
        // Arrange
        var tags = new List<string>();
        var cut = Render<IrTagInput>(p => p
            .Add(x => x.Value, tags)
            .Add(x => x.AvailableTags, CreateSampleTags()));

        // Act - type to open dropdown (typing sets _highlightedIndex = 0)
        var input = cut.Find("input.ir-tag-input-field");
        await input.FocusAsync(new FocusEventArgs());
        await input.InputAsync(new ChangeEventArgs { Value = "c" });

        // Verify dropdown is open with options
        cut.WaitForState(() => cut.FindAll(".ir-tag-input-option").Count > 0);

        // First option should be highlighted after typing
        var options = cut.FindAll(".ir-tag-input-option");
        options.Should().NotBeEmpty();
        options[0].ClassList.Should().Contain("highlighted");

        // Press down arrow to move to second option
        await input.KeyDownAsync(new KeyboardEventArgs { Key = "ArrowDown" });

        // Second option should now be highlighted
        options = cut.FindAll(".ir-tag-input-option");
        options[1].ClassList.Should().Contain("highlighted");
    }

    [Test]
    public void ChipText_ShowsTagName()
    {
        // Arrange
        var tags = new List<string> { "a-long-tag-name" };

        // Act
        var cut = Render<IrTagInput>(p => p
            .Add(x => x.Value, tags)
            .Add(x => x.AvailableTags, new List<TagDto>()));

        // Assert
        var chipText = cut.Find(".ir-tag-input-chip-text");
        chipText.TextContent.Should().Be("a-long-tag-name");
        chipText.GetAttribute("title").Should().Be("a-long-tag-name");
    }

    [Test]
    public async Task ClickingOption_AddsTag()
    {
        // Arrange
        var tags = new List<string>();
        List<string>? newValue = null;

        var cut = Render<IrTagInput>(p => p
            .Add(x => x.Value, tags)
            .Add(x => x.AvailableTags, CreateSampleTags())
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<List<string>>(this, v =>
            {
                newValue = v;
            })));

        // Act - open dropdown and click an option
        var input = cut.Find("input.ir-tag-input-field");
        await input.FocusAsync(new FocusEventArgs());

        var option = cut.Find(".ir-tag-input-option");
        await option.ClickAsync(new MouseEventArgs());

        // Assert
        newValue.Should().NotBeNull();
        newValue.Should().HaveCount(1);
    }

    [Test]
    public void SelectedTags_NotShownInDropdown()
    {
        // Arrange
        var tags = new List<string> { "recipes" };

        // Act
        var cut = Render<IrTagInput>(p => p
            .Add(x => x.Value, tags)
            .Add(x => x.AvailableTags, CreateSampleTags()));

        // Open dropdown
        var input = cut.Find("input.ir-tag-input-field");
        input.Focus();

        // Assert - "recipes" should not appear in suggestions since it's already selected
        var optionNames = cut.FindAll(".ir-tag-input-option-name")
            .Select(o => o.TextContent)
            .ToList();
        optionNames.Should().NotContain("recipes");
    }

    [Test]
    public void IdParameter_AppliedToInput()
    {
        // Act
        var cut = Render<IrTagInput>(p => p
            .Add(x => x.Value, new List<string>())
            .Add(x => x.AvailableTags, new List<TagDto>())
            .Add(x => x.Id, "my-tag-input"));

        // Assert
        var input = cut.Find("input.ir-tag-input-field");
        input.Id.Should().Be("my-tag-input");
    }
}
