using Microsoft.AspNetCore.Components;

namespace GTDApp.Web.Components.IR;

public partial class IrInlineSelect<TValue> : ComponentBase
{
    [Parameter]
    public TValue? Value { get; set; }

    [Parameter]
    public EventCallback<TValue?> ValueChanged { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// Visual variant for the badge styling.
    /// </summary>
    [Parameter]
    public IrInlineSelectVariant Variant { get; set; } = IrInlineSelectVariant.Default;

    /// <summary>
    /// Callback invoked after the value changes.
    /// Use this for async save operations.
    /// </summary>
    [Parameter]
    public EventCallback OnChange { get; set; }

    private string VariantClass => Variant switch
    {
        IrInlineSelectVariant.Status => "ir-inline-select-status",
        IrInlineSelectVariant.Priority => "ir-inline-select-priority",
        _ => ""
    };

    private string GetValueClass()
    {
        // For status/priority variants, add value-specific class for coloring
        var stringValue = Value?.ToString()?.ToLowerInvariant() ?? "";

        if (Variant == IrInlineSelectVariant.Status)
        {
            return stringValue switch
            {
                "active" => "ir-inline-select-active",
                "onhold" => "ir-inline-select-onhold",
                "completed" => "ir-inline-select-completed",
                "cancelled" => "ir-inline-select-cancelled",
                _ => ""
            };
        }

        if (Variant == IrInlineSelectVariant.Priority)
        {
            return stringValue switch
            {
                "urgent" => "ir-inline-select-urgent",
                "high" => "ir-inline-select-high",
                "normal" => "ir-inline-select-normal",
                "low" => "ir-inline-select-low",
                _ => ""
            };
        }

        return "";
    }

    private async Task HandleChange(ChangeEventArgs e)
    {
        var stringValue = e.Value?.ToString();

        TValue? newValue = default;

        if (!string.IsNullOrEmpty(stringValue))
        {
            var targetType = Nullable.GetUnderlyingType(typeof(TValue)) ?? typeof(TValue);

            if (targetType.IsEnum)
            {
                if (Enum.TryParse(targetType, stringValue, out var enumValue))
                {
                    newValue = (TValue)enumValue;
                }
            }
            else if (targetType == typeof(int))
            {
                if (int.TryParse(stringValue, out var intValue))
                {
                    newValue = (TValue)(object)intValue;
                }
            }
            else if (targetType == typeof(string))
            {
                newValue = (TValue)(object)stringValue;
            }
        }

        await ValueChanged.InvokeAsync(newValue);

        if (OnChange.HasDelegate)
        {
            await OnChange.InvokeAsync();
        }
    }
}
