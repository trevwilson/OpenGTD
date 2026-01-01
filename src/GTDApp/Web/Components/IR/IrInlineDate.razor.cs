using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace GTDApp.Web.Components.IR;

public partial class IrInlineDate : ComponentBase
{
    private bool _isEditing;
    private bool _needsFocus;
    private ElementReference _inputRef;

    [Inject] private IJSRuntime JS { get; set; } = default!;

    /// <summary>
    /// The current date value.
    /// </summary>
    [Parameter]
    public DateTime? Value { get; set; }

    [Parameter]
    public EventCallback<DateTime?> ValueChanged { get; set; }

    /// <summary>
    /// Label prefix shown before the date (e.g., "Due", "Start").
    /// </summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>
    /// Callback invoked after the value changes.
    /// Use this for async save operations.
    /// </summary>
    [Parameter]
    public EventCallback OnChange { get; set; }

    /// <summary>
    /// If true, the field cannot be edited.
    /// </summary>
    [Parameter]
    public bool ReadOnly { get; set; }

    private void StartEditing()
    {
        if (ReadOnly) return;
        _isEditing = true;
        _needsFocus = true;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_needsFocus)
        {
            _needsFocus = false;
            try
            {
                await JS.InvokeVoidAsync("eval",
                    "(() => { const el = document.querySelector('.ir-inline-date-input'); if(el) el.focus(); })()");
            }
            catch (JSDisconnectedException) { }
        }
    }

    private async Task HandleChange(ChangeEventArgs e)
    {
        var stringValue = e.Value?.ToString();

        DateTime? newValue = null;
        if (!string.IsNullOrEmpty(stringValue) && DateTime.TryParse(stringValue, out var parsed))
        {
            newValue = parsed;
        }

        _isEditing = false;
        await ValueChanged.InvokeAsync(newValue);

        if (OnChange.HasDelegate)
        {
            await OnChange.InvokeAsync();
        }
    }

    private void HandleBlur()
    {
        // Close editing without changing value
        _isEditing = false;
    }

    private static string FormatDate(DateTime date)
    {
        var today = DateTime.Today;
        if (date.Date == today) return "Today";
        if (date.Date == today.AddDays(1)) return "Tomorrow";
        if (date.Date == today.AddDays(-1)) return "Yesterday";

        var daysAway = (date.Date - today).Days;
        if (daysAway > 0 && daysAway < 7) return date.ToString("dddd");

        // Same year - no need for year
        if (date.Year == today.Year) return date.ToString("MMM d");

        return date.ToString("MMM d, yyyy");
    }
}
