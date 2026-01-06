using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace GTDApp.Web.Components.IR;

public partial class IrInput : ComponentBase
{
    [Parameter]
    public string? Value { get; set; }

    [Parameter]
    public EventCallback<string?> ValueChanged { get; set; }

    [Parameter]
    public string Type { get; set; } = "text";

    private ElementReference _inputRef;

    public async Task FocusAsync()
    {
        await _inputRef.FocusAsync();
    }

    [Parameter]
    public string? Placeholder { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public bool ReadOnly { get; set; }

    /// <summary>
    /// If true, updates on every keystroke. If false (default), updates on blur/enter.
    /// </summary>
    [Parameter]
    public bool Immediate { get; set; }

    /// <summary>
    /// Callback invoked when Enter key is pressed.
    /// </summary>
    [Parameter]
    public EventCallback OnEnter { get; set; }

    private async Task HandleKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter" && OnEnter.HasDelegate)
        {
            await OnEnter.InvokeAsync();
        }
    }

    private async Task HandleChange(ChangeEventArgs e)
    {
        if (!Immediate)
        {
            await ValueChanged.InvokeAsync(e.Value?.ToString());
        }
    }

    private async Task HandleInput(ChangeEventArgs e)
    {
        if (Immediate)
        {
            await ValueChanged.InvokeAsync(e.Value?.ToString());
        }
    }
}
