using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace GTDApp.Web.Components.IR;

public enum DatePickerDisplayMode
{
    Input,
    Tag
}

public partial class IrDatePicker : ComponentBase
{
    [Inject] private IJSRuntime JS { get; set; } = default!;

    [Parameter] public DateTime? Value { get; set; }
    [Parameter] public EventCallback<DateTime?> ValueChanged { get; set; }
    [Parameter] public EventCallback OnChange { get; set; }
    [Parameter] public string? Label { get; set; }
    [Parameter] public DatePickerDisplayMode DisplayMode { get; set; } = DatePickerDisplayMode.Input;
    [Parameter] public List<DatePreset>? Presets { get; set; }
    [Parameter] public string Placeholder { get; set; } = "Select date...";
    [Parameter] public bool ReadOnly { get; set; }

    private bool _isOpen;
    private bool _showMonthYearSelector;
    private string _searchText = "";
    private DateTime _displayMonth;
    private DateTime? _highlightedDate;
    private int _highlightedPresetIndex = -1;
    private ElementReference _inputRef;
    private ElementReference _triggerRef;
    private bool _shouldFocusInput;
    private bool _shouldFlipUp;
    private bool _shouldCheckPosition;

    private const int PanelHeight = 420; // Approximate height of the full panel

    private List<DatePreset> EffectivePresets => Presets ?? DatePreset.DefaultPresets;

    private List<DatePreset> FilteredPresets
    {
        get
        {
            if (string.IsNullOrWhiteSpace(_searchText))
                return EffectivePresets;

            // If input parses as a date, hide presets
            if (DateParser.TryParse(_searchText) != null)
                return [];

            return EffectivePresets
                .Where(p => p.Label.Contains(_searchText, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
    }

    protected override void OnParametersSet()
    {
        // Initialize display month to value or today
        _displayMonth = Value?.Date ?? DateTime.Today;
        _displayMonth = new DateTime(_displayMonth.Year, _displayMonth.Month, 1);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_shouldCheckPosition)
        {
            _shouldCheckPosition = false;
            try
            {
                _shouldFlipUp = await JS.InvokeAsync<bool>(
                    "DropdownPosition.shouldFlipUp",
                    _triggerRef,
                    PanelHeight);
                StateHasChanged();
            }
            catch
            {
                // Ignore position check errors
            }
        }

        if (_shouldFocusInput)
        {
            _shouldFocusInput = false;
            try
            {
                await JS.InvokeVoidAsync("eval", $"document.querySelector('.ir-date-picker__search')?.focus()");
            }
            catch
            {
                // Ignore focus errors (e.g., element not yet rendered)
            }
        }
    }

    private void OpenPicker()
    {
        if (ReadOnly) return;

        _isOpen = true;
        _searchText = "";
        _showMonthYearSelector = false;
        _highlightedPresetIndex = -1;
        _highlightedDate = Value;
        _displayMonth = Value?.Date ?? DateTime.Today;
        _displayMonth = new DateTime(_displayMonth.Year, _displayMonth.Month, 1);
        _shouldFocusInput = true;
        _shouldCheckPosition = true;
    }

    private void ClosePicker()
    {
        _isOpen = false;
        _searchText = "";
        _showMonthYearSelector = false;
        _shouldFlipUp = false;
    }

    private void HandleTriggerClick()
    {
        if (_isOpen)
            ClosePicker();
        else
            OpenPicker();
    }

    // Public methods for programmatic control (e.g., keyboard shortcuts)

    /// <summary>
    /// Opens the date picker panel.
    /// </summary>
    public void Open()
    {
        OpenPicker();
        StateHasChanged();
    }

    /// <summary>
    /// Closes the date picker panel.
    /// </summary>
    public void Close()
    {
        ClosePicker();
        StateHasChanged();
    }

    /// <summary>
    /// Toggles the date picker panel open/closed.
    /// </summary>
    public void Toggle()
    {
        if (_isOpen)
            ClosePicker();
        else
            OpenPicker();
        StateHasChanged();
    }

    private async Task SelectDate(DateTime? date)
    {
        Value = date;
        await ValueChanged.InvokeAsync(date);
        await OnChange.InvokeAsync();
        ClosePicker();
    }

    private async Task SelectPreset(DatePreset preset)
    {
        await SelectDate(preset.GetDate());
    }

    private async Task ClearValue()
    {
        await SelectDate(null);
    }

    private void OnSearchInput(ChangeEventArgs e)
    {
        _searchText = e.Value?.ToString() ?? "";

        // Try to parse input as date
        var parsedDate = DateParser.TryParse(_searchText);
        if (parsedDate.HasValue)
        {
            _highlightedDate = parsedDate;
            _highlightedPresetIndex = -1; // No preset highlighted when we have a valid date
            // Navigate calendar to that month
            _displayMonth = new DateTime(parsedDate.Value.Year, parsedDate.Value.Month, 1);
        }
        else
        {
            _highlightedDate = Value;
            // Auto-highlight first filtered preset when typing (for Enter selection)
            var filtered = FilteredPresets;
            _highlightedPresetIndex = filtered.Count > 0 && !string.IsNullOrEmpty(_searchText) ? 0 : -1;
        }
    }

    private async Task OnKeyDown(KeyboardEventArgs e)
    {
        switch (e.Key)
        {
            case "Escape":
                ClosePicker();
                break;

            case "Enter":
                await ConfirmSelection();
                break;

            case "ArrowDown":
                NavigatePresets(1);
                break;

            case "ArrowUp":
                NavigatePresets(-1);
                break;

            case "ArrowLeft":
                if (string.IsNullOrEmpty(_searchText))
                    NavigateCalendar(-1);
                break;

            case "ArrowRight":
                if (string.IsNullOrEmpty(_searchText))
                    NavigateCalendar(1);
                break;
        }
    }

    private async Task ConfirmSelection()
    {
        // Priority: highlighted preset > parsed date > empty clears > highlighted calendar date
        if (_highlightedPresetIndex >= 0 && _highlightedPresetIndex < FilteredPresets.Count)
        {
            await SelectPreset(FilteredPresets[_highlightedPresetIndex]);
        }
        else if (DateParser.TryParse(_searchText) is { } parsedDate)
        {
            await SelectDate(parsedDate);
        }
        else if (string.IsNullOrEmpty(_searchText))
        {
            // Enter on empty input clears the date
            await ClearValue();
        }
        else if (_highlightedDate.HasValue)
        {
            // Non-empty search text that didn't parse, but calendar has highlighted date
            await SelectDate(_highlightedDate);
        }
    }

    private void NavigatePresets(int direction)
    {
        var presets = FilteredPresets;
        if (presets.Count == 0) return;

        _highlightedPresetIndex += direction;

        if (_highlightedPresetIndex < 0)
            _highlightedPresetIndex = presets.Count - 1;
        else if (_highlightedPresetIndex >= presets.Count)
            _highlightedPresetIndex = 0;
    }

    private void NavigateCalendar(int days)
    {
        var baseDate = _highlightedDate ?? Value ?? DateTime.Today;
        _highlightedDate = baseDate.AddDays(days);

        // Update display month if needed
        if (_highlightedDate.Value.Month != _displayMonth.Month ||
            _highlightedDate.Value.Year != _displayMonth.Year)
        {
            _displayMonth = new DateTime(_highlightedDate.Value.Year, _highlightedDate.Value.Month, 1);
        }
    }

    private void PreviousMonth()
    {
        _displayMonth = _displayMonth.AddMonths(-1);
    }

    private void NextMonth()
    {
        _displayMonth = _displayMonth.AddMonths(1);
    }

    private void ToggleMonthYearSelector()
    {
        _showMonthYearSelector = !_showMonthYearSelector;
    }

    private void SelectMonth(int month)
    {
        _displayMonth = new DateTime(_displayMonth.Year, month, 1);
        _showMonthYearSelector = false;
    }

    private void PreviousYear()
    {
        _displayMonth = _displayMonth.AddYears(-1);
    }

    private void NextYear()
    {
        _displayMonth = _displayMonth.AddYears(1);
    }

    // Calendar grid helpers

    private IEnumerable<DateTime> GetCalendarDays()
    {
        // Start from the first day of the month
        var firstOfMonth = _displayMonth;
        // Go back to the Sunday of that week
        var startDate = firstOfMonth.AddDays(-(int)firstOfMonth.DayOfWeek);

        // Generate 6 weeks (42 days) to cover all possible month layouts
        for (int i = 0; i < 42; i++)
        {
            yield return startDate.AddDays(i);
        }
    }

    private static bool IsToday(DateTime date) => date.Date == DateTime.Today;
    private bool IsSelected(DateTime date) => Value.HasValue && date.Date == Value.Value.Date;
    private bool IsHighlighted(DateTime date) => _highlightedDate.HasValue && date.Date == _highlightedDate.Value.Date;
    private bool IsCurrentMonth(DateTime date) => date.Month == _displayMonth.Month && date.Year == _displayMonth.Year;

    // Display formatting

    private string FormatDisplayValue()
    {
        if (!Value.HasValue)
            return Placeholder;

        return FormatDate(Value.Value);
    }

    private static string FormatDate(DateTime date)
    {
        var today = DateTime.Today;
        var diff = (date.Date - today).Days;

        return diff switch
        {
            0 => "Today",
            1 => "Tomorrow",
            -1 => "Yesterday",
            > 1 and <= 7 => date.ToString("dddd"), // Day name for next 7 days
            _ when date.Year == today.Year => date.ToString("MMM d"),
            _ => date.ToString("MMM d, yyyy")
        };
    }

    private string GetMonthYearDisplay() => _displayMonth.ToString("MMMM yyyy");

    private static string GetMonthAbbreviation(int month) => new DateTime(2000, month, 1).ToString("MMM");
}
