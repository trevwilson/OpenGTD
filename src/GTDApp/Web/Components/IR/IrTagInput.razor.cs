using GTDApp.Features.Reference;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace GTDApp.Web.Components.IR;

public partial class IrTagInput : ComponentBase
{
    private ElementReference _containerRef;
    private ElementReference _inputRef;
    private string _inputText = string.Empty;
    private bool _isDropdownOpen;
    private int _highlightedIndex;
    private bool _preventKeyDefault;
    private List<TagDto> _filteredTags = new();

    [Parameter]
    public List<string> Value { get; set; } = new();

    [Parameter]
    public EventCallback<List<string>> ValueChanged { get; set; }

    [Parameter]
    public List<TagDto> AvailableTags { get; set; } = new();

    [Parameter]
    public string Placeholder { get; set; } = "Add tags...";

    [Parameter]
    public string? Id { get; set; }

    protected override void OnParametersSet()
    {
        UpdateFilteredTags();
    }

    private void UpdateFilteredTags()
    {
        if (AvailableTags == null || Value == null)
        {
            _filteredTags = new();
            return;
        }

        var selectedTags = Value.ToHashSet(StringComparer.OrdinalIgnoreCase);

        _filteredTags = AvailableTags
            .Where(t => !selectedTags.Contains(t.Name))
            .Where(t => string.IsNullOrWhiteSpace(_inputText) ||
                        t.Name.Contains(_inputText, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(t => t.Name.StartsWith(_inputText, StringComparison.OrdinalIgnoreCase))
            .ThenBy(t => t.Name)
            .Take(10)
            .ToList();
    }

    private bool ShouldShowCreateOption()
    {
        if (string.IsNullOrWhiteSpace(_inputText))
            return false;

        var trimmedInput = _inputText.Trim();

        // Don't show if exact match exists (case-insensitive)
        var exactMatchExists = AvailableTags.Any(t =>
            t.Name.Equals(trimmedInput, StringComparison.OrdinalIgnoreCase));

        // Don't show if already selected
        var alreadySelected = Value.Any(t =>
            t.Equals(trimmedInput, StringComparison.OrdinalIgnoreCase));

        return !exactMatchExists && !alreadySelected;
    }

    private void OpenDropdown()
    {
        if (_isDropdownOpen) return;

        _isDropdownOpen = true;
        UpdateFilteredTags();
        _highlightedIndex = _filteredTags.Count > 0 ? 0 : (ShouldShowCreateOption() ? 0 : -1);
    }

    private void CloseDropdown()
    {
        _isDropdownOpen = false;
        _highlightedIndex = 0;
    }

    private async Task HandleBlur()
    {
        // Delay to allow click events on dropdown to fire first
        await Task.Delay(150);
        CloseDropdown();
    }

    private void HandleInput(ChangeEventArgs e)
    {
        _inputText = e.Value?.ToString() ?? string.Empty;
        UpdateFilteredTags();

        // Reset highlight to first option when typing
        _highlightedIndex = _filteredTags.Count > 0 ? 0 : (ShouldShowCreateOption() ? 0 : -1);

        if (!_isDropdownOpen)
        {
            _isDropdownOpen = true;
        }
    }

    private async Task HandleKeyDown(KeyboardEventArgs e)
    {
        _preventKeyDefault = false;

        var totalOptions = _filteredTags.Count + (ShouldShowCreateOption() ? 1 : 0);
        var maxIndex = totalOptions - 1;

        switch (e.Key)
        {
            case "ArrowDown":
                _preventKeyDefault = true;
                if (!_isDropdownOpen)
                {
                    OpenDropdown();
                }
                else if (totalOptions > 0)
                {
                    _highlightedIndex = _highlightedIndex >= maxIndex ? 0 : _highlightedIndex + 1;
                }
                break;

            case "ArrowUp":
                _preventKeyDefault = true;
                if (_isDropdownOpen && totalOptions > 0)
                {
                    _highlightedIndex = _highlightedIndex <= 0 ? maxIndex : _highlightedIndex - 1;
                }
                break;

            case "Enter":
                _preventKeyDefault = true;
                await SelectHighlighted();
                break;

            case "Tab":
                // Add current input as tag if there's text
                if (!string.IsNullOrWhiteSpace(_inputText))
                {
                    _preventKeyDefault = true;
                    await AddTagFromInput();
                }
                else
                {
                    CloseDropdown();
                }
                break;

            case "Escape":
                _preventKeyDefault = true;
                _inputText = string.Empty;
                CloseDropdown();
                break;

            case "Backspace":
                if (string.IsNullOrEmpty(_inputText) && Value.Count > 0)
                {
                    await RemoveTag(Value[^1]);
                }
                break;
        }
    }

    private async Task SelectHighlighted()
    {
        if (_highlightedIndex >= 0 && _highlightedIndex < _filteredTags.Count)
        {
            await SelectTag(_filteredTags[_highlightedIndex].Name);
        }
        else if (ShouldShowCreateOption() && _highlightedIndex == _filteredTags.Count)
        {
            await CreateAndAddTag(_inputText);
        }
        else if (!string.IsNullOrWhiteSpace(_inputText))
        {
            await AddTagFromInput();
        }
    }

    private async Task AddTagFromInput()
    {
        var tagName = _inputText.Trim();
        if (string.IsNullOrEmpty(tagName))
            return;

        // Check if exact match exists in available tags (use that casing)
        var existingTag = AvailableTags.FirstOrDefault(t =>
            t.Name.Equals(tagName, StringComparison.OrdinalIgnoreCase));

        if (existingTag != null)
        {
            await SelectTag(existingTag.Name);
        }
        else
        {
            await CreateAndAddTag(tagName);
        }
    }

    private async Task SelectTag(string tagName)
    {
        if (Value.Any(t => t.Equals(tagName, StringComparison.OrdinalIgnoreCase)))
            return;

        var newValue = new List<string>(Value) { tagName };
        Value = newValue;
        await ValueChanged.InvokeAsync(newValue);

        _inputText = string.Empty;
        UpdateFilteredTags();
        _highlightedIndex = _filteredTags.Count > 0 ? 0 : -1;
    }

    private async Task CreateAndAddTag(string tagName)
    {
        var trimmedName = tagName.Trim();
        if (string.IsNullOrEmpty(trimmedName))
            return;

        if (Value.Any(t => t.Equals(trimmedName, StringComparison.OrdinalIgnoreCase)))
            return;

        var newValue = new List<string>(Value) { trimmedName };
        Value = newValue;
        await ValueChanged.InvokeAsync(newValue);

        _inputText = string.Empty;
        UpdateFilteredTags();
        _highlightedIndex = _filteredTags.Count > 0 ? 0 : -1;
    }

    private async Task RemoveTag(string tagName)
    {
        var newValue = Value.Where(t => !t.Equals(tagName, StringComparison.OrdinalIgnoreCase)).ToList();
        Value = newValue;
        await ValueChanged.InvokeAsync(newValue);
        UpdateFilteredTags();
    }

    private async Task FocusInput()
    {
        try
        {
            await _inputRef.FocusAsync();
        }
        catch
        {
            // Ignore if element not available
        }
    }

    private static string TruncateText(string text, int maxLength)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
            return text;
        return text[..(maxLength - 3)] + "...";
    }
}
