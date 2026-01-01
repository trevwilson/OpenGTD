using Microsoft.AspNetCore.Components;

namespace GTDApp.Web.Components.IR;

public partial class IrCheckbox : ComponentBase {
    [Parameter]
    public bool Value { get; set; }

    [Parameter]
    public EventCallback<bool> ValueChanged { get; set; }

    [Parameter]
    public string? Label { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    private async Task HandleChange(ChangeEventArgs e)
    {
        var newValue = (bool)(e.Value ?? false);
        await ValueChanged.InvokeAsync(newValue);
    }
}
