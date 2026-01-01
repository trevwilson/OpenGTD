using Microsoft.AspNetCore.Components;

namespace GTDApp.Web.Components.IR;

public partial class IrSelect<TValue> : ComponentBase
{
    [Parameter]
    public TValue? Value { get; set; }

    [Parameter]
    public EventCallback<TValue?> ValueChanged { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    private async Task HandleChange(ChangeEventArgs e)
    {
        var stringValue = e.Value?.ToString();

        if (string.IsNullOrEmpty(stringValue))
        {
            await ValueChanged.InvokeAsync(default);
            return;
        }

        var targetType = Nullable.GetUnderlyingType(typeof(TValue)) ?? typeof(TValue);

        if (targetType.IsEnum)
        {
            if (Enum.TryParse(targetType, stringValue, out var enumValue))
            {
                await ValueChanged.InvokeAsync((TValue)enumValue);
            }
        }
        else if (targetType == typeof(int))
        {
            if (int.TryParse(stringValue, out var intValue))
            {
                await ValueChanged.InvokeAsync((TValue)(object)intValue);
            }
        }
        else if (targetType == typeof(Guid))
        {
            if (Guid.TryParse(stringValue, out var guidValue))
            {
                await ValueChanged.InvokeAsync((TValue)(object)guidValue);
            }
        }
        else
        {
            // String or other convertible types
            await ValueChanged.InvokeAsync((TValue)(object)stringValue);
        }
    }
}
