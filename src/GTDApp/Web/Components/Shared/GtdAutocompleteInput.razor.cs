using GTDApp.Features.Contexts;
using GTDApp.Features.Inbox;
using GTDApp.Features.Projects;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace GTDApp.Web.Components.Shared;

public partial class GtdAutocompleteInput : ComponentBase
{
    private ElementReference _inputRef;
    private bool _showDropdown;
    private int _selectedIndex;
    private bool _preventKeyDefault;
    private string _currentTrigger = string.Empty;
    private int _triggerPosition;
    private List<AutocompleteOption> _filteredOptions = new();

    // Cached data
    private IReadOnlyList<ContextDto> _contexts = Array.Empty<ContextDto>();
    private IReadOnlyList<ProjectDto> _projects = Array.Empty<ProjectDto>();
    private bool _dataLoaded;

    // Blur handling
    private bool _ignoreNextBlur;

    [Inject]
    private IContextService ContextService { get; set; } = default!;

    [Inject]
    private IProjectService ProjectService { get; set; } = default!;

    [Inject]
    private IInboxParserService ParserService { get; set; } = default!;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    [Parameter]
    public string? Value { get; set; }

    [Parameter]
    public EventCallback<string?> ValueChanged { get; set; }

    [Parameter]
    public string? Placeholder { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public EventCallback OnEnter { get; set; }

    /// <summary>
    /// Output parameter: the current parse result for live preview.
    /// </summary>
    [Parameter]
    public ParseResult? ParseResult { get; set; }

    [Parameter]
    public EventCallback<ParseResult?> ParseResultChanged { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        if (_dataLoaded) return;

        var contextTask = ContextService.GetActiveContextsAsync();
        var projectTask = ProjectService.GetActiveProjectsAsync();

        _contexts = await contextTask;
        _projects = await projectTask;
        _dataLoaded = true;
    }

    private async Task HandleInput(ChangeEventArgs e)
    {
        var newValue = e.Value?.ToString() ?? string.Empty;
        Value = newValue;
        await ValueChanged.InvokeAsync(newValue);

        // Update parse result for live preview
        await UpdateParseResultAsync(newValue);

        // Check for trigger characters
        await DetectTriggerAsync(newValue);
    }

    private async Task UpdateParseResultAsync(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            ParseResult = null;
        }
        else
        {
            ParseResult = ParserService.Parse(text, _contexts, _projects);
        }
        await ParseResultChanged.InvokeAsync(ParseResult);
    }

    private async Task DetectTriggerAsync(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            CloseDropdown();
            return;
        }

        // Get cursor position from JS
        var cursorPos = await GetCursorPositionAsync();
        if (cursorPos < 0 || cursorPos > text.Length)
        {
            CloseDropdown();
            return;
        }

        // Find the trigger by scanning backwards from cursor
        var triggerInfo = FindTrigger(text, cursorPos);

        if (triggerInfo.HasValue)
        {
            _currentTrigger = triggerInfo.Value.Trigger;
            _triggerPosition = triggerInfo.Value.Position;
            var prefix = triggerInfo.Value.Prefix;

            UpdateFilteredOptions(prefix);

            if (_filteredOptions.Count > 0)
            {
                _showDropdown = true;
                _selectedIndex = 0;
            }
            else
            {
                CloseDropdown();
            }
        }
        else
        {
            CloseDropdown();
        }
    }

    private static (string Trigger, int Position, string Prefix)? FindTrigger(string text, int cursorPos)
    {
        // Scan backwards from cursor to find a trigger character
        for (int i = cursorPos - 1; i >= 0; i--)
        {
            var c = text[i];

            // Stop at whitespace - no trigger in current word
            if (char.IsWhiteSpace(c))
                return null;

            // Check for trigger characters
            if (c == '@' || c == '+' || c == '#' || c == '~' || c == '!')
            {
                // Must be at start or after whitespace
                if (i == 0 || char.IsWhiteSpace(text[i - 1]))
                {
                    var trigger = c.ToString();
                    var prefix = text.Substring(i + 1, cursorPos - i - 1).ToLowerInvariant();
                    return (trigger, i, prefix);
                }
            }
        }

        return null;
    }

    private void UpdateFilteredOptions(string prefix)
    {
        _filteredOptions.Clear();

        switch (_currentTrigger)
        {
            case "@":
                // Filter contexts
                var matchingContexts = _contexts
                    .Where(c => c.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    .Take(8)
                    .Select(c => new AutocompleteOption(
                        $"@{c.Name}",
                        c.DisplayName,
                        c.Icon,
                        AutocompleteOptionType.Context,
                        c.Id,
                        c.Name
                    ));
                _filteredOptions.AddRange(matchingContexts);
                break;

            case "+":
            case "#":
                // Filter projects
                var matchingProjects = _projects
                    .Where(p => p.Title.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    .Take(7)
                    .Select(p => new AutocompleteOption(
                        $"{_currentTrigger}{NormalizeForMatch(p.Title)}",
                        p.Title,
                        null,
                        AutocompleteOptionType.Project,
                        p.Id,
                        p.Title
                    ));
                _filteredOptions.AddRange(matchingProjects);

                // Add "Create new project" option if prefix has content
                if (!string.IsNullOrEmpty(prefix))
                {
                    _filteredOptions.Add(new AutocompleteOption(
                        $"+new:{prefix}",
                        $"Create \"{prefix}\"",
                        "+",
                        AutocompleteOptionType.NewProject,
                        null,
                        prefix
                    ));
                }
                break;

            case "~":
                // Destination options
                var destinations = new List<(string value, string label)>
                {
                    ("someday", "Someday/Maybe"),
                    ("later", "Someday/Maybe"),
                    ("maybe", "Someday/Maybe"),
                    ("ref", "Reference"),
                    ("reference", "Reference"),
                    ("trash", "Trash/Delete"),
                    ("delete", "Trash/Delete")
                };

                var matchingDests = destinations
                    .Where(d => d.value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    .DistinctBy(d => d.label)
                    .Take(5)
                    .Select(d => new AutocompleteOption(
                        $"~{d.value}",
                        d.label,
                        GetDestinationIcon(d.value),
                        AutocompleteOptionType.Destination,
                        null,
                        d.value
                    ));
                _filteredOptions.AddRange(matchingDests);
                break;

            case "!":
                // Priority options
                var priorities = new List<(string value, string label, string hint)>
                {
                    ("urgent", "Urgent", "!4"),
                    ("high", "High", "!3"),
                    ("normal", "Normal", "!2"),
                    ("low", "Low", "!1")
                };

                var matchingPrios = priorities
                    .Where(p => p.value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) 
                                || p.hint.EndsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    .Take(4)
                    .Select(p => new AutocompleteOption(
                        $"!{p.value}",
                        p.label,
                        null,
                        AutocompleteOptionType.Priority,
                        null,
                        p.value,
                        p.hint
                    ));
                _filteredOptions.AddRange(matchingPrios);
                break;
        }
    }

    private static string GetDestinationIcon(string dest) => dest switch
    {
        "someday" or "later" or "maybe" => "...",
        "ref" or "reference" => "#",
        "trash" or "delete" => "x",
        _ => ""
    };

    private static string NormalizeForMatch(string text)
    {
        return text.ToLowerInvariant().Replace(' ', '-');
    }

    private async Task HandleKeyDown(KeyboardEventArgs e)
    {
        _preventKeyDefault = false;

        if (!_showDropdown)
        {
            if (e.Key == "Enter" && OnEnter.HasDelegate)
            {
                await OnEnter.InvokeAsync();
            }
            return;
        }

        switch (e.Key)
        {
            case "ArrowDown":
                _preventKeyDefault = true;
                _selectedIndex = (_selectedIndex + 1) % _filteredOptions.Count;
                break;

            case "ArrowUp":
                _preventKeyDefault = true;
                _selectedIndex = (_selectedIndex - 1 + _filteredOptions.Count) % _filteredOptions.Count;
                break;

            case "Tab":
            case "Enter":
                _preventKeyDefault = true;
                if (_selectedIndex >= 0 && _selectedIndex < _filteredOptions.Count)
                {
                    _ignoreNextBlur = true;
                    await SelectOptionAsync(_filteredOptions[_selectedIndex]);
                }
                break;

            case "Escape":
                _preventKeyDefault = true;
                CloseDropdown();
                break;
        }
    }

    private async Task SelectOption(AutocompleteOption option)
    {
        _ignoreNextBlur = true;
        await SelectOptionAsync(option);
    }

    private async Task SelectOptionAsync(AutocompleteOption option)
    {
        if (string.IsNullOrEmpty(Value)) return;

        // Replace the trigger + prefix with the selected value
        var beforeTrigger = Value.Substring(0, _triggerPosition);
        var cursorPos = await GetCursorPositionAsync();
        var afterCursor = cursorPos < Value.Length ? Value.Substring(cursorPos) : "";

        // Build new value: text before trigger + selected token + text after cursor
        var newValue = beforeTrigger + option.InsertText + (afterCursor.StartsWith(' ') ? "" : " ") + afterCursor.TrimStart();

        Value = newValue.Trim();
        await ValueChanged.InvokeAsync(Value);

        // Update parse result
        await UpdateParseResultAsync(Value);

        // Close dropdown and reset prevent flag before re-render
        CloseDropdown();
        _preventKeyDefault = false;  // Reset so next keystroke isn't prevented
        StateHasChanged();

        // Refocus input using Blazor's native focus
        await _inputRef.FocusAsync();
    }

    private void CloseDropdown()
    {
        _showDropdown = false;
        _selectedIndex = 0;
        _currentTrigger = string.Empty;
        _filteredOptions.Clear();
    }

    private static void HandleFocus()
    {
        // Could refresh data here if stale
    }

    private async void HandleBlur()
    {
        if (_ignoreNextBlur)
        {
            _ignoreNextBlur = false;
            return;
        }

        // Delay to allow click on dropdown item
        await Task.Delay(150);
        CloseDropdown();
        StateHasChanged();
    }

    private async Task<int> GetCursorPositionAsync()
    {
        try
        {
            return await JS.InvokeAsync<int>("eval", "document.querySelector('.ir-autocomplete-wrapper input')?.selectionStart ?? -1");
        }
        catch
        {
            return Value?.Length ?? 0;
        }
    }

    private record AutocompleteOption(
        string InsertText,
        string Label,
        string? Icon,
        AutocompleteOptionType Type,
        int? Id,
        string Value,
        string? Hint = null
    );

    private enum AutocompleteOptionType
    {
        Context,
        Project,
        NewProject,
        Destination,
        Priority
    }
}
