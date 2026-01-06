using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace GTDApp.Web.Components.IR;

public partial class IrSearchInput : ComponentBase, IDisposable
{
    private string? _inputValue;
    private System.Timers.Timer? _debounceTimer;
    private const int DebounceMs = 100;

    [Parameter]
    public string? Value { get; set; }

    [Parameter]
    public EventCallback<string?> ValueChanged { get; set; }

    [Parameter]
    public string Placeholder { get; set; } = "Search...";

    protected override void OnParametersSet()
    {
        // Sync input value with bound value (for external changes)
        if (_inputValue != Value)
        {
            _inputValue = Value;
        }
    }

    private void HandleInput(ChangeEventArgs e)
    {
        _inputValue = e.Value?.ToString();
        RestartDebounceTimer();
    }

    private async Task HandleKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Escape")
        {
            await ClearSearch();
        }
    }

    private void RestartDebounceTimer()
    {
        _debounceTimer?.Stop();
        _debounceTimer?.Dispose();

        _debounceTimer = new System.Timers.Timer(DebounceMs);
        _debounceTimer.Elapsed += async (_, _) =>
        {
            _debounceTimer?.Stop();
            await InvokeAsync(async () =>
            {
                await ValueChanged.InvokeAsync(_inputValue);
            });
        };
        _debounceTimer.AutoReset = false;
        _debounceTimer.Start();
    }

    private async Task ClearSearch()
    {
        _debounceTimer?.Stop();
        _inputValue = string.Empty;
        await ValueChanged.InvokeAsync(string.Empty);
    }

    public void Dispose()
    {
        _debounceTimer?.Stop();
        _debounceTimer?.Dispose();
        GC.SuppressFinalize(this);
    }
}
