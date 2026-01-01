using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace GTDApp.Web.Components.IR;

public partial class IrInlineTextarea : ComponentBase
{
    private bool _isEditing;
    private bool _needsFocus;
    private string _editValue = "";
    private ElementReference _textareaRef;

    [Inject] private IJSRuntime JS { get; set; } = default!;

    /// <summary>
    /// The current text value.
    /// </summary>
    [Parameter]
    public string? Value { get; set; }

    [Parameter]
    public EventCallback<string?> ValueChanged { get; set; }

    /// <summary>
    /// Callback invoked when editing completes (blur).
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
    /// Number of visible text rows in edit mode.
    /// </summary>
    [Parameter]
    public int Rows { get; set; } = 3;

    /// <summary>
    /// If true, the field cannot be edited.
    /// </summary>
    [Parameter]
    public bool ReadOnly { get; set; }

    private void StartEditing()
    {
        if (ReadOnly) return;

        _editValue = Value ?? "";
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
                    "(() => { const el = document.querySelector('.ir-inline-textarea-editing'); if(el) { el.focus(); el.setSelectionRange(el.value.length, el.value.length); } })()");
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
        // For textarea, Enter creates newlines. Only Escape cancels.
        if (e.Key == "Escape")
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
