using FluentValidation;
using GTDApp.Features.Attachments;
using GTDApp.Features.Contexts;
using GTDApp.Shared.Validation;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace GTDApp.Features.Actions.UI;

public partial class EditActionModal : ComponentBase, IAsyncDisposable
{
    [Parameter] public bool Show { get; set; }
    [Parameter] public EventCallback<bool> ShowChanged { get; set; }
    [Parameter] public int? ActionId { get; set; }
    [Parameter] public EventCallback OnSaved { get; set; }

    [Inject]
    private IActionService ActionService { get; set; } = default!;

    [Inject]
    private IContextService ContextService { get; set; } = default!;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    [Inject]
    private IAttachmentService AttachmentService { get; set; } = default!;

    private ActionItemDto _actionDto = new();
    private List<AttachmentDto> _attachments = new();
    private List<ContextDto> _contexts = new();
    private List<ActionItemDto> _availableTasks = new();
    private Dictionary<int, ActionItemStatus> _prerequisiteStatuses = new();
    private bool _isLoading;
    private bool _isSaving;
    private string? _errorMessage;
    private Dictionary<string, List<string>> _fieldErrors = new();
    private bool _showAddPrerequisiteModal;
    private int? _selectedPrerequisiteId;
    private string? _dependencyErrorMessage;

    private DotNetObjectReference<EditActionModal>? _dotNetRef;
    private bool _keyboardRegistered;

    protected override async Task OnParametersSetAsync()
    {
        if (Show && ActionId.HasValue)
        {
            await LoadAction();
            await RegisterKeyboardHandler();
        }
        else if (!Show && _keyboardRegistered)
        {
            await UnregisterKeyboardHandler();
        }
    }

    private async Task RegisterKeyboardHandler()
    {
        if (_keyboardRegistered) return;
        _dotNetRef = DotNetObjectReference.Create(this);
        var shortcuts = new[] { "c", "i", "n", "t", "b", "u", "l" };
        await JS.InvokeVoidAsync("GTD.formKeyboard.register", _dotNetRef, shortcuts, "EditActionModal");
        _keyboardRegistered = true;
    }

    private async Task UnregisterKeyboardHandler()
    {
        if (!_keyboardRegistered) return;
        await JS.InvokeVoidAsync("GTD.formKeyboard.unregister");
        _keyboardRegistered = false;
    }

    [JSInvokable]
    public async Task HandleKeyPress(string key, bool ctrl, bool shift, bool alt)
    {
        if (_showAddPrerequisiteModal) return; // Don't handle if sub-modal is open

        var lowerKey = key.ToLowerInvariant();

        // Ctrl+Enter to save
        if (key == "Ctrl+Enter" || (key == "Enter" && ctrl))
        {
            if (!string.IsNullOrWhiteSpace(_actionDto.Title))
            {
                await HandleSave();
            }
            return;
        }

        // Escape to close
        if (key == "Escape")
        {
            await Close();
            return;
        }

        // Field focus shortcuts
        var elementId = lowerKey switch
        {
            "c" => "edit-action-context",
            "i" => "edit-action-priority",
            "n" => "edit-action-energy",
            "t" => "edit-action-time",
            "b" => "edit-action-start",
            "u" => "edit-action-due",
            "l" => "edit-action-deadline",
            _ => null
        };

        if (elementId != null)
        {
            await JS.InvokeVoidAsync("GTD.formKeyboard.focusElement", elementId);
        }
    }

    [JSInvokable]
    public Task HandleInputEnter(string elementId, string value)
    {
        // Could handle Enter in specific inputs if needed
        return Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        if (_keyboardRegistered)
        {
            try
            {
                await JS.InvokeVoidAsync("GTD.formKeyboard.unregister");
            }
            catch { /* Ignore disposal errors */ }
        }
        _dotNetRef?.Dispose();
        GC.SuppressFinalize(this);
    }

    private async Task LoadAction()
    {
        _isLoading = true;
        _errorMessage = null;

        try
        {
            _contexts = await ContextService.GetActiveContextsAsync();
            var action = await ActionService.GetByIdAsync(ActionId!.Value);

            if (action == null)
            {
                _errorMessage = "Action not found.";
                return;
            }

            _actionDto = action;
            _attachments = await AttachmentService.GetByActionItemIdAsync(action.Id);
            await LoadPrerequisiteStatuses();
            await LoadAvailableTasks();
        }
        catch (Exception ex)
        {
            _errorMessage = $"Error loading action: {ex.Message}";
        }
        finally
        {
            _isLoading = false;
        }
    }

    private async Task HandleSave()
    {
        if (!ActionId.HasValue) return;

        _isSaving = true;
        _errorMessage = null;
        _fieldErrors = new();

        try
        {
            await ActionService.UpdateAsync(ActionId.Value, _actionDto);
            await OnSaved.InvokeAsync();
            await Close();
        }
        catch (ValidationException ex)
        {
            _fieldErrors = ValidationErrorHelper.ToFieldErrors(ex.Errors);
            // Only show banner if no field-specific errors (shouldn't happen, but defensive)
            if (_fieldErrors.Count == 0)
            {
                _errorMessage = $"Validation failed: {ex.Message}";
            }
        }
        catch (Exception ex)
        {
            _errorMessage = $"Error saving action: {ex.Message}";
        }
        finally
        {
            _isSaving = false;
        }
    }

    private async Task Close()
    {
        await UnregisterKeyboardHandler();
        Show = false;
        await ShowChanged.InvokeAsync(false);
        _actionDto = new();
        _attachments = new();
        _errorMessage = null;
        _fieldErrors = new();
        _showAddPrerequisiteModal = false;
        _selectedPrerequisiteId = null;
        _dependencyErrorMessage = null;
        _prerequisiteStatuses.Clear();
    }

    private async Task LoadPrerequisiteStatuses()
    {
        _prerequisiteStatuses.Clear();
        foreach (var prereq in _actionDto.Prerequisites)
        {
            var prereqTask = await ActionService.GetByIdAsync(prereq.PrerequisiteTaskId);
            if (prereqTask != null)
            {
                _prerequisiteStatuses[prereq.PrerequisiteTaskId] = prereqTask.Status;
            }
        }
    }

    private async Task LoadAvailableTasks()
    {
        var filter = new ActionFilterDto { Status = ActionItemStatus.Active };
        var allTasks = await ActionService.GetAllActionsAsync(filter);

        var excludedIds = new HashSet<int> { _actionDto.Id };
        excludedIds.UnionWith(_actionDto.Prerequisites.Select(p => p.PrerequisiteTaskId));

        _availableTasks = allTasks
            .Where(t => !excludedIds.Contains(t.Id))
            .OrderBy(t => t.Title)
            .ToList();
    }

    private void ShowAddPrerequisiteModal()
    {
        _showAddPrerequisiteModal = true;
        _selectedPrerequisiteId = null;
        _dependencyErrorMessage = null;
    }

    private void CloseAddPrerequisiteModal()
    {
        _showAddPrerequisiteModal = false;
        _selectedPrerequisiteId = null;
        _dependencyErrorMessage = null;
    }

    private async Task AddPrerequisite()
    {
        if (!_selectedPrerequisiteId.HasValue || !ActionId.HasValue) return;

        _dependencyErrorMessage = null;
        _isSaving = true;

        try
        {
            await ActionService.AddDependencyAsync(ActionId.Value, _selectedPrerequisiteId.Value);
            await LoadAction();
            CloseAddPrerequisiteModal();
        }
        catch (Exception ex)
        {
            _dependencyErrorMessage = ex.Message;
        }
        finally
        {
            _isSaving = false;
        }
    }

    private async Task RemovePrerequisite(int prerequisiteTaskId)
    {
        if (!ActionId.HasValue) return;

        _isSaving = true;
        _errorMessage = null;

        try
        {
            await ActionService.RemoveDependencyAsync(ActionId.Value, prerequisiteTaskId);
            await LoadAction();
        }
        catch (Exception ex)
        {
            _errorMessage = $"Error removing prerequisite: {ex.Message}";
        }
        finally
        {
            _isSaving = false;
        }
    }

    private async Task HandleDeleteAttachment(AttachmentDto attachment)
    {
        await AttachmentService.DeleteAsync(attachment.Id);
        await ReloadAttachments();
    }

    private async Task ReloadAttachments()
    {
        if (ActionId.HasValue)
        {
            _attachments = await AttachmentService.GetByActionItemIdAsync(ActionId.Value);
            StateHasChanged();
        }
    }
}
