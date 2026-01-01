using Microsoft.AspNetCore.Components;

namespace GTDApp.Web.Components.IR;

public partial class IrModal : ComponentBase
{
    [Parameter]
    public string Title { get; set; } = "";

    [Parameter]
    public bool Show { get; set; }

    [Parameter]
    public EventCallback OnClose { get; set; }

    [Parameter]
    public IrModalSize Size { get; set; } = IrModalSize.Default;

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public RenderFragment? FooterContent { get; set; }

    /// <summary>
    /// If true, clicking the backdrop closes the modal. Default is true.
    /// </summary>
    [Parameter]
    public bool CloseOnBackdropClick { get; set; } = true;

    private string SizeClass => Size switch
    {
        IrModalSize.Large => "ir-modal-lg",
        _ => ""
    };

    private async Task HandleBackdropClick()
    {
        if (CloseOnBackdropClick)
        {
            await OnClose.InvokeAsync();
        }
    }
}
