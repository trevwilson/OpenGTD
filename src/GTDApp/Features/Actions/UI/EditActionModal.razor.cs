using FluentValidation;
using GTDApp.Features.Attachments;
using GTDApp.Features.Contexts;
using GTDApp.Shared;
using GTDApp.Shared.Validation;
using GTDApp.Web.Components.IR;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace GTDApp.Features.Actions.UI;

public partial class EditActionModal : ComponentBase, IAsyncDisposable
{
    [Parameter] public bool Show { get; set; }
    [Parameter] public EventCallback<bool> ShowChanged { get; set; }
    /// <summary>
    /// The action ID to edit. If null, the modal operates in create mode.
    /// </summary>
    [Parameter] public int? ActionId { get; set; }
    [Parameter] public EventCallback OnSaved { get; set; }

    // Create mode defaults
    [Parameter] public int? DefaultProjectId { get; set; }
    [Parameter] public bool DefaultIsNextAction { get; set; }

    private bool IsCreateMode => !ActionId.HasValue;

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
    private bool _showHelp;

    private DotNetObjectReference<EditActionModal>? _dotNetRef;
    private bool _keyboardRegistered;

    // Component references for programmatic control
    private IrInput? _titleInput;
    private IrTextarea? _descriptionInput;
    private IrRichSelect<ContextDto, int?>? _contextSelect;
    private IrRichSelect<PriorityOption, Priority>? _prioritySelect;
    private IrRichSelect<EnergyOption, EnergyLevel?>? _energySelect;
    private IrRichSelect<TimeOption, int?>? _timeSelect;
    private IrDatePicker? _startDatePicker;
    private IrDatePicker? _dueDatePicker;
    private IrDatePicker? _deadlinePicker;

    // Helper option types for rich selects
    private record EnergyOption(EnergyLevel Level, string Label, string Icon);
    private record PriorityOption(Priority Value, string Label);
    private record TimeOption(int Minutes, string Label);

    private static readonly IReadOnlyList<EnergyOption> _energyOptions = new[]
    {
        new EnergyOption(EnergyLevel.Low, "Low", "🔋"),
        new EnergyOption(EnergyLevel.Medium, "Medium", "⚡"),
        new EnergyOption(EnergyLevel.High, "High", "🔥"),
    };

    private static readonly IReadOnlyList<PriorityOption> _priorityOptions = new[]
    {
        new PriorityOption(Priority.None, "None"),
        new PriorityOption(Priority.Low, "Low"),
        new PriorityOption(Priority.Normal, "Normal"),
        new PriorityOption(Priority.High, "High"),
        new PriorityOption(Priority.Urgent, "Urgent"),
    };

    private static readonly IReadOnlyList<TimeOption> _timeOptions = new[]
    {
        new TimeOption(5, "5 min"),
        new TimeOption(15, "15 min"),
        new TimeOption(30, "30 min"),
        new TimeOption(60, "1 hour"),
        new TimeOption(120, "2 hours"),
    };

    protected override async Task OnParametersSetAsync()
    {
        if (Show)
        {
            if (IsCreateMode)
            {
                await InitializeForCreate();
            }
            else
            {
                await LoadAction();
            }
            await RegisterKeyboardHandler();
        }
        else if (!Show && _keyboardRegistered)
        {
            await UnregisterKeyboardHandler();
        }
    }

    private async Task InitializeForCreate()
    {
        _isLoading = true;
        _errorMessage = null;

        try
        {
            _contexts = await ContextService.GetActiveContextsAsync();
            _actionDto = new ActionItemDto
            {
                Status = ActionItemStatus.Active,
                Priority = Priority.None,
                IsNextAction = DefaultIsNextAction,
                ProjectId = DefaultProjectId
            };
            _attachments = new();
            _availableTasks = new();
            _prerequisiteStatuses.Clear();
        }
        catch (Exception ex)
        {
            _errorMessage = $"Error initializing: {ex.Message}";
        }
        finally
        {
            _isLoading = false;
        }
    }

    private async Task RegisterKeyboardHandler()
    {
        if (_keyboardRegistered) return;
        _dotNetRef = DotNetObjectReference.Create(this);
        // Alt+key shortcuts matching ProcessPage: H=Headline, D=Description, C=Context, I=prIority,
        // E=Energy, T=Time, S=Start, U=dUe, L=deadLine, N=NextAction toggle
        var shortcuts = new[] { "h", "d", "c", "i", "e", "t", "s", "u", "l", "n" };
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

        // Escape to close
        if (key == "Escape")
        {
            await Close();
            return;
        }

        // Help toggle
        if (key == "?")
        {
            _showHelp = !_showHelp;
            StateHasChanged();
            return;
        }

        // Alt+Enter to save
        if (key == "Alt+Enter")
        {
            if (!string.IsNullOrWhiteSpace(_actionDto.Title))
            {
                await HandleSave();
            }
            return;
        }

        // Alt+N: Toggle NextAction
        if (key == "Alt+N")
        {
            _actionDto.IsNextAction = !_actionDto.IsNextAction;
            StateHasChanged();
            return;
        }

        // Close any open dropdowns before switching to a new field
        await CloseAllDropdowns();
        StateHasChanged();
        await Task.Yield(); // Allow UI to update before opening new dropdown

        // Alt+key: Handle all field shortcuts via component refs
        switch (key)
        {
            case "Alt+H":
                if (_titleInput != null) await _titleInput.FocusAsync();
                return;
            case "Alt+D":
                if (_descriptionInput != null) await _descriptionInput.FocusAsync();
                return;
            case "Alt+C":
                _contextSelect?.Toggle();
                StateHasChanged();
                return;
            case "Alt+I":
                _prioritySelect?.Toggle();
                StateHasChanged();
                return;
            case "Alt+E":
                _energySelect?.Toggle();
                StateHasChanged();
                return;
            case "Alt+T":
                _timeSelect?.Toggle();
                StateHasChanged();
                return;
            case "Alt+S":
                _startDatePicker?.Toggle();
                StateHasChanged();
                return;
            case "Alt+U":
                _dueDatePicker?.Toggle();
                StateHasChanged();
                return;
            case "Alt+L":
                _deadlinePicker?.Toggle();
                StateHasChanged();
                return;
        }
    }

    private async Task CloseAllDropdowns()
    {
        var closeTasks = new List<Task>();
        if (_contextSelect != null) closeTasks.Add(_contextSelect.Close());
        if (_prioritySelect != null) closeTasks.Add(_prioritySelect.Close());
        if (_energySelect != null) closeTasks.Add(_energySelect.Close());
        if (_timeSelect != null) closeTasks.Add(_timeSelect.Close());
        _startDatePicker?.Close();
        _dueDatePicker?.Close();
        _deadlinePicker?.Close();
        if (closeTasks.Count > 0) await Task.WhenAll(closeTasks);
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
        _isSaving = true;
        _errorMessage = null;
        _fieldErrors = new();

        try
        {
            if (IsCreateMode)
            {
                await ActionService.CreateAsync(_actionDto);
            }
            else
            {
                await ActionService.UpdateAsync(ActionId!.Value, _actionDto);
            }
            await OnSaved.InvokeAsync();
            await Close();
        }
        catch (ValidationException ex)
        {
            _fieldErrors = ValidationErrorHelper.ToFieldErrors(ex.Errors);
            if (_fieldErrors.Count == 0)
            {
                _errorMessage = $"Validation failed: {ex.Message}";
            }
        }
        catch (Exception ex)
        {
            _errorMessage = $"Error {(IsCreateMode ? "creating" : "saving")} action: {ex.Message}";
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
        _showHelp = false;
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
