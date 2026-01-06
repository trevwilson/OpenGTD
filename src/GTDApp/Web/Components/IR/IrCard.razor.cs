using GTDApp.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace GTDApp.Web.Components.IR;

public partial class IrCard
{
    [Parameter]
    public string Title { get; set; } = "";

    [Parameter]
    public string? Description { get; set; }

    [Parameter]
    public Priority Priority { get; set; } = Priority.None;

    [Parameter]
    public string? BadgeText { get; set; }

    [Parameter]
    public RenderFragment? HeaderBadges { get; set; }

    [Parameter]
    public RenderFragment? Tags { get; set; }

    [Parameter]
    public RenderFragment? Actions { get; set; }

    [Parameter]
    public EventCallback OnComplete { get; set; }

    [Parameter]
    public EventCallback OnClick { get; set; }

    private string PriorityClass => Priority switch
    {
        Priority.Low => "priority-low",
        Priority.Normal => "priority-normal",
        Priority.High => "priority-high",
        Priority.Urgent => "priority-urgent",
        _ => ""  // No accent for None/unset priority
    };

    private async Task HandleClick()
    {
        if (OnClick.HasDelegate)
        {
            await OnClick.InvokeAsync();
        }
    }

    private async Task HandleKeyDown(KeyboardEventArgs e)
    {
        if (OnClick.HasDelegate && (e.Key == "Enter" || e.Key == " "))
        {
            await OnClick.InvokeAsync();
        }
    }
}
