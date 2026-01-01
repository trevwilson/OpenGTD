using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace GTDApp.Web.Components.IR;

public partial class IrInlineText : ComponentBase
{
    private bool _isEditing;
    private bool _needsFocus;
    private string _editValue = "";
    private ElementReference _inputRef;

    [Inject] private IJSRuntime JS { get; set; } = default!;

    /// <summary>
    /// The current text value.
    /// </summary>
    [Parameter]
    public string? Value { get; set; }

    [Parameter]
    public EventCallback<string?> ValueChanged { get; set; }

    /// <summary>
    /// Callback invoked when editing completes (blur or Enter).
    /// Use this for async save operations.
    /// </summary>
    [Parameter]
    public EventCallback OnSave { get; set; }

    /// <summary>
    /// Placeholder text shown when value is empty.
    /// </summary>
    [Parameter]
    public string? Placeholder { get; set; }

    /// <summary>
    /// Size variant affecting typography.
    /// </summary>
    [Parameter]
    public IrInlineTextSize Size { get; set; } = IrInlineTextSize.Default;

    /// <summary>
    /// If true, the field cannot be edited.
    /// </summary>
    [Parameter]
    public bool ReadOnly { get; set; }

    /// <summary>
    /// Optional keyboard shortcut hint shown next to the edit icon (e.g., "Alt+H").
    /// </summary>
    [Parameter]
    public string? KeyboardHint { get; set; }

    private string SizeClass => Size switch
    {
        IrInlineTextSize.Title => "title",
        IrInlineTextSize.Large => "large",
        IrInlineTextSize.Small => "small",
        _ => "default"
    };

    /// <summary>
    /// Programmatically enter edit mode. Call via @ref for keyboard shortcuts.
    /// </summary>
    public void StartEditing()
    {
        if (ReadOnly) return;

        _editValue = Value ?? "";
        _isEditing = true;
        _needsFocus = true;
        StateHasChanged();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_needsFocus)
        {
            _needsFocus = false;
            try
            {
                await JS.InvokeVoidAsync("eval",
                    "(() => { const el = document.querySelector('.ir-inline-text-editing'); if(el) { el.focus(); el.setSelectionRange(el.value.length, el.value.length); } })()");
            }
            catch (JSDisconnectedException) { }
        }
    }

    private void HandleInput(ChangeEventArgs e)
    {
        _editValue = e.Value?.ToString() ?? "";
    }

    private async Task HandleBlur()
    {
        await CommitEdit();
    }

    private async Task HandleKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter")
        {
            await CommitEdit();
        }
        else if (e.Key == "Escape")
        {
            CancelEdit();
        }
    }

    private async Task CommitEdit()
    {
        _isEditing = false;

        // Only update if value actually changed
        if (_editValue != (Value ?? ""))
        {
            await ValueChanged.InvokeAsync(string.IsNullOrWhiteSpace(_editValue) ? null : _editValue);

            if (OnSave.HasDelegate)
            {
                await OnSave.InvokeAsync();
            }
        }
    }

    private void CancelEdit()
    {
        _editValue = Value ?? "";
        _isEditing = false;
    }
}
