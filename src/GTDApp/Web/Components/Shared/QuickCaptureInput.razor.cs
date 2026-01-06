using GTDApp.Features.Contexts;
using GTDApp.Features.Inbox;
using GTDApp.Features.Projects;
using Microsoft.AspNetCore.Components;

namespace GTDApp.Web.Components.Shared;

public partial class QuickCaptureInput : ComponentBase
{
    private string _inputValue = string.Empty;
    private ParseResult? _parseResult;
    private IReadOnlyList<ContextDto> _contexts = Array.Empty<ContextDto>();
    private IReadOnlyList<ProjectDto> _projects = Array.Empty<ProjectDto>();
    private bool _captureSuccess;
    private string? _errorMessage;

    [Inject]
    private IInboxService InboxService { get; set; } = default!;

    [Inject]
    private IContextService ContextService { get; set; } = default!;

    [Inject]
    private IProjectService ProjectService { get; set; } = default!;

    [Inject]
    private ILogger<QuickCaptureInput> Logger { get; set; } = default!;

    [Parameter]
    public string Placeholder { get; set; } = "Quick capture... (@context, +project, 5min, !high)";

    [Parameter]
    public EventCallback OnCaptured { get; set; }

    protected override async Task OnInitializedAsync()
    {
        _contexts = await ContextService.GetActiveContextsAsync();
        _projects = await ProjectService.GetActiveProjectsAsync();
    }

    private async Task CaptureItem()
    {
        if (string.IsNullOrWhiteSpace(_inputValue))
            return;

        _errorMessage = null;

        try
        {
            await InboxService.CreateAsync(_inputValue.Trim());
            _inputValue = string.Empty;
            _parseResult = null;

            // Trigger success flash
            _captureSuccess = true;
            StateHasChanged();

            await Task.Delay(300);
            _captureSuccess = false;

            // Notify parent
            if (OnCaptured.HasDelegate)
            {
                await OnCaptured.InvokeAsync();
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to capture inbox item: {Title}", _inputValue);
            _errorMessage = "Failed to capture. Please try again.";
        }
    }

    private void OnInputChange()
    {
        _errorMessage = null;
    }

    private bool HasDetectedMetadata()
    {
        if (_parseResult is null) return false;
        return _parseResult.ContextId.HasValue
            || _parseResult.ProjectId.HasValue
            || !string.IsNullOrEmpty(_parseResult.PendingProjectName)
            || _parseResult.TimeMinutes.HasValue
            || _parseResult.Priority.HasValue
            || _parseResult.DueDate.HasValue
            || _parseResult.Destination.HasValue;
    }

    private string GetContextDisplayName(int contextId)
    {
        var displayName = _contexts.FirstOrDefault(c => c.Id == contextId)?.DisplayName ?? "Unknown";
        return displayName.TrimStart('@');
    }

    private string GetProjectName(int projectId)
    {
        return _projects.FirstOrDefault(p => p.Id == projectId)?.Title ?? "Unknown";
    }

    private static string FormatTime(int minutes)
    {
        if (minutes < 60)
            return $"{minutes}min";
        var hours = minutes / 60;
        var remainingMinutes = minutes % 60;
        return remainingMinutes > 0 ? $"{hours}h {remainingMinutes}min" : $"{hours}h";
    }
}
