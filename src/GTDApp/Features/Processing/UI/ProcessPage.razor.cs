using GTDApp.Features.Actions;
using GTDApp.Features.Contexts;
using GTDApp.Features.Inbox;
using GTDApp.Features.Projects;
using GTDApp.Shared;
using GTDApp.Web.Components.IR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace GTDApp.Features.Processing.UI;

public partial class ProcessPage : ComponentBase, IAsyncDisposable
{
    private bool _loading = true;
    private bool _processing;
    private InboxItemDto? _currentItem;
    private List<ContextDto> _contexts = new();
    private List<ProjectDto> _projects = new();
    private int _processedCount;
    private int _totalCount;
    private string? _errorMessage;
    private Dictionary<string, List<string>> _fieldErrors = new();

    [Parameter] public int? ItemId { get; set; }
    private bool _singleItemMode => ItemId.HasValue;

    private ProcessingDestination? _selectedDestination;
    private string? _pendingProjectName;

    private ConvertToActionDto _actionDto = new();
    private ConvertToProjectDto _projectDto = new();
    private ConvertToSomedayMaybeDto _somedayDto = new();
    private ConvertToReferenceDto _referenceDto = new();

    private string _editedTitle = string.Empty;
    private bool _isEditingDescription;
    private IrInlineText? _titleInlineText;

    private string? _activeDropdown;
    private bool _showHelp;

    private DotNetObjectReference<ProcessPage>? _keyboardRef;

    // Undo stack for processing mistakes
    private const int MaxUndoStackSize = 10;
    private readonly Stack<ProcessedItemRecord> _undoStack = new();
    private string? _undoToastMessage;
    private DateTime? _undoToastExpiry;

    // Rich select component references for programmatic open
    private IrRichSelect<ContextDto, int?>? _contextSelect;
    private IrRichSelect<ProjectDto, int?>? _projectSelect;
    private IrRichSelect<TimeOption, int?>? _timeSelect;
    private IrRichSelect<EnergyOption, EnergyLevel?>? _energySelect;
    private IrRichSelect<PriorityOption, Priority>? _prioritySelect;
    private IrRichSelect<DateOption, DateTime?>? _dueDateSelect;
    private IrRichSelect<DateOption, DateTime?>? _startDateSelect;
    private IrRichSelect<DateOption, DateTime?>? _deadlineSelect;
    private IrRichSelect<PriorityOption, Priority>? _projectPrioritySelect;
    private IrRichSelect<DateOption, DateTime?>? _projectDeadlineSelect;

    // Initial Action (within Project) component refs
    private IrRichSelect<ContextDto, int?>? _initContextSelect;
    private IrRichSelect<TimeOption, int?>? _initTimeSelect;
    private IrRichSelect<EnergyOption, EnergyLevel?>? _initEnergySelect;
    private IrRichSelect<PriorityOption, Priority?>? _initPrioritySelect;
    private IrRichSelect<DateOption, DateTime?>? _initDueDateSelect;

    [Inject]
    private IInboxService InboxService { get; set; } = default!;

    [Inject]
    private IProcessingService ProcessingService { get; set; } = default!;

    [Inject]
    private IContextService ContextService { get; set; } = default!;

    [Inject]
    private IProjectService ProjectService { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    // Helper option types for simple dropdowns
    private record TimeOption(int Minutes, string Label);
    private record EnergyOption(EnergyLevel Level, string Label, string Icon);
    private record PriorityOption(Priority Value, string Label, string CssClass);
    private record DateOption(DateTime? Date, string Label, bool IsCustom = false);

    // Static option lists
    private static readonly IReadOnlyList<TimeOption> _timeOptions = new[]
    {
        new TimeOption(5, "5 min"),
        new TimeOption(10, "10 min"),
        new TimeOption(15, "15 min"),
        new TimeOption(30, "30 min"),
        new TimeOption(45, "45 min"),
        new TimeOption(60, "1 hour"),
        new TimeOption(90, "1.5 hours"),
        new TimeOption(120, "2 hours"),
    };

    private static readonly IReadOnlyList<EnergyOption> _energyOptions = new[]
    {
        new EnergyOption(EnergyLevel.Low, "Low — Can do when tired", "🔋"),
        new EnergyOption(EnergyLevel.Medium, "Medium — Normal focus", "⚡"),
        new EnergyOption(EnergyLevel.High, "High — Need to be sharp", "🔥"),
    };

    private static readonly IReadOnlyList<PriorityOption> _priorityOptions = new[]
    {
        new PriorityOption(Priority.Urgent, "Urgent", "ir-priority-urgent"),
        new PriorityOption(Priority.High, "High", "ir-priority-high"),
        new PriorityOption(Priority.Normal, "Normal", "ir-priority-normal"),
        new PriorityOption(Priority.Low, "Low", "ir-priority-low"),
    };

    // Date options are computed dynamically since they're relative to today
    private static DateOption[] GetDueDateOptions() => new[]
    {
        new DateOption(DateTime.Today, "Today"),
        new DateOption(DateTime.Today.AddDays(1), "Tomorrow"),
        new DateOption(GetNextWeekday(DateTime.Today, DayOfWeek.Monday), $"Next Monday ({GetNextWeekday(DateTime.Today, DayOfWeek.Monday):MMM d})"),
        new DateOption(DateTime.Today.AddDays(7), $"In 1 week ({DateTime.Today.AddDays(7):MMM d})"),
        new DateOption(DateTime.Today.AddMonths(1), $"In 1 month ({DateTime.Today.AddMonths(1):MMM d})"),
    };

    private static DateOption[] GetStartDateOptions() => new[]
    {
        new DateOption(DateTime.Today, "Today"),
        new DateOption(DateTime.Today.AddDays(1), "Tomorrow"),
        new DateOption(GetNextWeekday(DateTime.Today, DayOfWeek.Monday), $"Next Monday ({GetNextWeekday(DateTime.Today, DayOfWeek.Monday):MMM d})"),
        new DateOption(DateTime.Today.AddDays(7), $"In 1 week ({DateTime.Today.AddDays(7):MMM d})"),
    };

    private static DateOption[] GetDeadlineOptions() => new[]
    {
        new DateOption(DateTime.Today.AddDays(7), $"In 1 week ({DateTime.Today.AddDays(7):MMM d})"),
        new DateOption(DateTime.Today.AddMonths(1), $"In 1 month ({DateTime.Today.AddMonths(1):MMM d})"),
        new DateOption(DateTime.Today.AddMonths(3), $"In 3 months ({DateTime.Today.AddMonths(3):MMM d})"),
        new DateOption(DateTime.Today.AddMonths(6), $"In 6 months ({DateTime.Today.AddMonths(6):MMM d})"),
    };

    protected override async Task OnInitializedAsync()
    {
        var contextsTask = ContextService.GetActiveContextsAsync();
        var projectsTask = ProjectService.GetActiveProjectsAsync();
        await Task.WhenAll(contextsTask, projectsTask);

        _contexts = contextsTask.Result;
        _projects = projectsTask.Result;

        if (_singleItemMode)
            await LoadSpecificItem(ItemId!.Value);
        else
            await LoadNextItem();

        _loading = false;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _keyboardRef = DotNetObjectReference.Create(this);
            await JS.InvokeVoidAsync("GTD.processingKeyboard.register", _keyboardRef);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_keyboardRef != null)
        {
            try { await JS.InvokeVoidAsync("GTD.processingKeyboard.unregister"); }
            catch (JSDisconnectedException) { }
            _keyboardRef.Dispose();
        }
        GC.SuppressFinalize(this);
    }

    // === Data Loading ===

    private string GetProgressSubtitle() => _loading || _currentItem == null ? "" : "Processing inbox";

    private async Task LoadNextItem()
    {
        if (_singleItemMode) { Navigation.NavigateTo("/inbox"); return; }
        _currentItem = await InboxService.GetNextUnprocessedItemAsync();
        _totalCount = await InboxService.GetUnprocessedCountAsync() + _processedCount;
        ResetForNewItem();
    }

    private async Task LoadSpecificItem(int itemId)
    {
        _currentItem = await InboxService.GetByIdAsync(itemId);
        _totalCount = 1;
        ResetForNewItem();
    }

    private void ResetForNewItem()
    {
        _errorMessage = null;
        _fieldErrors = new();
        _processing = false;
        _pendingProjectName = null;
        _activeDropdown = null;

        if (_currentItem != null)
        {
            InitializeFormsFromCurrentItem();
        }
        else
        {
            _selectedDestination = null;
        }
    }

    private void InitializeFormsFromCurrentItem()
    {
        if (_currentItem == null) return;

        _selectedDestination = _currentItem.SuggestedDestination;

        _actionDto = new ConvertToActionDto
        {
            InboxItemId = _currentItem.Id,
            Title = _currentItem.Title,
            Description = _currentItem.Description,
            ContextId = _currentItem.SuggestedContextId,
            ProjectId = _currentItem.SuggestedProjectId,
            Priority = _currentItem.SuggestedPriority ?? Priority.Normal,
            EstimatedMinutes = _currentItem.SuggestedTimeMinutes,
            DueDate = _currentItem.SuggestedDueDate?.ToDateTime(TimeOnly.MinValue),
            IsNextAction = true
        };

        _pendingProjectName = _currentItem.PendingProjectName;

        _projectDto = new ConvertToProjectDto
        {
            InboxItemId = _currentItem.Id,
            ProjectTitle = _currentItem.Title,
            ProjectDescription = _currentItem.Description,
            ProjectPriority = _currentItem.SuggestedPriority ?? Priority.Normal,
            ProjectDeadline = _currentItem.SuggestedDueDate?.ToDateTime(TimeOnly.MinValue)
        };

        _somedayDto = new ConvertToSomedayMaybeDto
        {
            InboxItemId = _currentItem.Id,
            Title = _currentItem.Title,
            Description = _currentItem.Description
        };

        _referenceDto = new ConvertToReferenceDto
        {
            InboxItemId = _currentItem.Id,
            Title = _currentItem.Title,
            Description = _currentItem.Description,
            FilePath = _currentItem.SourcePath
        };

        _editedTitle = _currentItem.Title;
    }

    // === Title Editing ===

    /// <summary>
    /// Syncs the edited title to all destination DTOs when IrInlineText saves.
    /// </summary>
    private void SyncTitleToAllDtos()
    {
        if (!string.IsNullOrWhiteSpace(_editedTitle))
        {
            _actionDto.Title = _editedTitle;
            _projectDto.ProjectTitle = _editedTitle;
            _somedayDto.Title = _editedTitle;
            _referenceDto.Title = _editedTitle;
        }
    }

    private async Task StartDescriptionEdit()
    {
        _isEditingDescription = true;
        StateHasChanged();           // Force immediate re-render request
        await Task.Yield();          // Let Blazor complete its render cycle
        await Task.Delay(50);        // Extra margin for DOM update
        await FocusElement("description-input");
    }

    private void OnDescriptionKeyDown(KeyboardEventArgs e)
    {
        // Escape closes description editor (Enter is allowed for multiline)
        if (e.Key == "Escape") _isEditingDescription = false;
    }

    // === Dropdowns ===

    private void CloseAllDropdowns() => _activeDropdown = null;

    private async Task CloseAllRichSelects()
    {
        // Close any open IrRichSelect dropdowns before opening a new one
        var closeTasks = new List<Task>();
        if (_contextSelect != null) closeTasks.Add(_contextSelect.Close());
        if (_projectSelect != null) closeTasks.Add(_projectSelect.Close());
        if (_timeSelect != null) closeTasks.Add(_timeSelect.Close());
        if (_energySelect != null) closeTasks.Add(_energySelect.Close());
        if (_prioritySelect != null) closeTasks.Add(_prioritySelect.Close());
        if (_dueDateSelect != null) closeTasks.Add(_dueDateSelect.Close());
        if (_startDateSelect != null) closeTasks.Add(_startDateSelect.Close());
        if (_deadlineSelect != null) closeTasks.Add(_deadlineSelect.Close());
        if (_projectPrioritySelect != null) closeTasks.Add(_projectPrioritySelect.Close());
        if (_projectDeadlineSelect != null) closeTasks.Add(_projectDeadlineSelect.Close());
        if (_initContextSelect != null) closeTasks.Add(_initContextSelect.Close());
        if (_initTimeSelect != null) closeTasks.Add(_initTimeSelect.Close());
        if (_initEnergySelect != null) closeTasks.Add(_initEnergySelect.Close());
        if (_initPrioritySelect != null) closeTasks.Add(_initPrioritySelect.Close());
        if (_initDueDateSelect != null) closeTasks.Add(_initDueDateSelect.Close());
        await Task.WhenAll(closeTasks);
    }

    // === Keyboard Handler (Alt+key modifier system) ===

    [JSInvokable]
    public async Task HandleKeyPress(string key, bool ctrl, bool shift, bool alt)
    {
        // Escape: Close dropdowns, cancel edits, close help
        if (key == "Escape")
        {
            if (_isEditingDescription) { _isEditingDescription = false; StateHasChanged(); return; }
            if (_activeDropdown != null) { CloseAllDropdowns(); StateHasChanged(); return; }
            if (_showHelp) { CloseHelp(); return; }
            // Blur any focused element
            await JS.InvokeVoidAsync("GTD.processingKeyboard.blurActiveElement");
            return;
        }

        // Help toggle (no modifier needed when not in input)
        if (key == "?")
        {
            ToggleHelp();
            StateHasChanged();
            return;
        }

        if (_currentItem == null) return;

        // Alt+Enter: Confirm processing
        if (key == "Alt+Enter")
        {
            if (_selectedDestination.HasValue && !_processing)
                await ConfirmProcessing();
            StateHasChanged();
            return;
        }

        // Alt+1-6: Destinations
        switch (key)
        {
            case "Alt+1": SelectDestination(ProcessingDestination.Action); StateHasChanged(); return;
            case "Alt+2": SelectDestination(ProcessingDestination.Project); StateHasChanged(); return;
            case "Alt+3": SelectDestination(ProcessingDestination.Delegate); StateHasChanged(); return;
            case "Alt+4": SelectDestination(ProcessingDestination.Reference); StateHasChanged(); return;
            case "Alt+5": SelectDestination(ProcessingDestination.SomedayMaybe); StateHasChanged(); return;
            case "Alt+6": SelectDestination(ProcessingDestination.Trash); StateHasChanged(); return;
        }

        // Alt+letter: Field navigation
        // Close any open dropdown before switching to a new field
        await CloseAllRichSelects();
        StateHasChanged();
        await Task.Yield(); // Allow UI to update before opening new dropdown

        switch (key)
        {
            // H = Headline (title)
            case "Alt+H":
                _titleInlineText?.StartEditing();
                StateHasChanged();
                return;

            // D = Description
            case "Alt+D":
                if (_selectedDestination == ProcessingDestination.Action || _selectedDestination == ProcessingDestination.Delegate)
                    await StartDescriptionEdit();
                StateHasChanged();
                return;

            // C = Context
            case "Alt+C":
                if (_selectedDestination == ProcessingDestination.Action || _selectedDestination == ProcessingDestination.Delegate)
                {
                    if (_contextSelect != null) await _contextSelect.Toggle();
                }
                else if (_selectedDestination == ProcessingDestination.Project && !string.IsNullOrEmpty(_projectDto.InitialActionTitle))
                {
                    if (_initContextSelect != null) await _initContextSelect.Toggle();
                }
                StateHasChanged();
                return;

            // P = Project (assign action to project)
            case "Alt+P":
                if (_selectedDestination == ProcessingDestination.Action || _selectedDestination == ProcessingDestination.Delegate)
                {
                    if (_projectSelect != null) await _projectSelect.Toggle();
                }
                StateHasChanged();
                return;

            // T = Time estimate
            case "Alt+T":
                if (_selectedDestination == ProcessingDestination.Action || _selectedDestination == ProcessingDestination.Delegate)
                {
                    if (_timeSelect != null) await _timeSelect.Toggle();
                }
                else if (_selectedDestination == ProcessingDestination.Project && !string.IsNullOrEmpty(_projectDto.InitialActionTitle))
                {
                    if (_initTimeSelect != null) await _initTimeSelect.Toggle();
                }
                StateHasChanged();
                return;

            // E = Energy
            case "Alt+E":
                if (_selectedDestination == ProcessingDestination.Action || _selectedDestination == ProcessingDestination.Delegate)
                {
                    if (_energySelect != null) await _energySelect.Toggle();
                }
                else if (_selectedDestination == ProcessingDestination.Project && !string.IsNullOrEmpty(_projectDto.InitialActionTitle))
                {
                    if (_initEnergySelect != null) await _initEnergySelect.Toggle();
                }
                StateHasChanged();
                return;

            // N = Next Action toggle
            case "Alt+N":
                if (_selectedDestination == ProcessingDestination.Action)
                {
                    _actionDto.IsNextAction = !_actionDto.IsNextAction;
                }
                StateHasChanged();
                return;

            // I = prIority
            case "Alt+I":
                if (_selectedDestination == ProcessingDestination.Action || _selectedDestination == ProcessingDestination.Delegate)
                {
                    if (_prioritySelect != null) await _prioritySelect.Toggle();
                }
                else if (_selectedDestination == ProcessingDestination.Project)
                {
                    if (_projectPrioritySelect != null) await _projectPrioritySelect.Toggle();
                }
                StateHasChanged();
                return;

            // U = dUe date
            case "Alt+U":
                if (_selectedDestination == ProcessingDestination.Action || _selectedDestination == ProcessingDestination.Delegate)
                {
                    if (_dueDateSelect != null) await _dueDateSelect.Toggle();
                }
                else if (_selectedDestination == ProcessingDestination.Project)
                {
                    if (_projectDeadlineSelect != null) await _projectDeadlineSelect.Toggle();
                }
                StateHasChanged();
                return;

            // S = Start date
            case "Alt+S":
                if (_selectedDestination == ProcessingDestination.Action || _selectedDestination == ProcessingDestination.Delegate)
                {
                    if (_startDateSelect != null) await _startDateSelect.Toggle();
                }
                StateHasChanged();
                return;

            // L = deadLine
            case "Alt+L":
                if (_selectedDestination == ProcessingDestination.Action || _selectedDestination == ProcessingDestination.Delegate)
                {
                    if (_deadlineSelect != null) await _deadlineSelect.Toggle();
                }
                StateHasChanged();
                return;

            // W = What (Desired Outcome for projects)
            case "Alt+W":
                if (_selectedDestination == ProcessingDestination.Project)
                    await FocusElement("desired-outcome-input");
                StateHasChanged();
                return;

            // F = First action
            case "Alt+F":
                if (_selectedDestination == ProcessingDestination.Project)
                    await FocusElement("initial-action-input");
                StateHasChanged();
                return;

            // Z = Undo (future)
            case "Alt+Z":
                await HandleUndo();
                StateHasChanged();
                return;
        }
    }

    private async Task FocusElement(string id)
    {
        await JS.InvokeVoidAsync("eval", $"document.getElementById('{id}')?.focus()");
    }

    // === Destination ===

    private void SelectDestination(ProcessingDestination destination)
    {
        _selectedDestination = destination;
        _errorMessage = null;
        _activeDropdown = null;
    }

    private void ToggleHelp() => _showHelp = !_showHelp;
    private void CloseHelp() => _showHelp = false;

    // === Processing ===

    private async Task ConfirmProcessing()
    {
        if (!_selectedDestination.HasValue || _currentItem == null || _processing)
            return;

        _processing = true;
        _errorMessage = null;

        // Capture original item for undo before processing
        var originalItem = _currentItem;

        try
        {
            var inboxItemId = _currentItem.Id;
            ProcessingResultDto result;

            switch (_selectedDestination.Value)
            {
                case ProcessingDestination.Action:
                    if (!string.IsNullOrEmpty(_pendingProjectName) && !_actionDto.ProjectId.HasValue)
                    {
                        var newProject = await ProjectService.CreateAsync(new CreateProjectDto { Title = _pendingProjectName });
                        _actionDto.ProjectId = newProject.Id;
                    }
                    result = await ProcessingService.ConvertToActionAsync(_actionDto);
                    break;

                case ProcessingDestination.Project:
                    result = await ProcessingService.ConvertToProjectAsync(_projectDto);
                    break;

                case ProcessingDestination.Delegate:
                    _actionDto.Description = $"[DELEGATED] {_actionDto.Description}".Trim();
                    result = await ProcessingService.ConvertToActionAsync(_actionDto);
                    break;

                case ProcessingDestination.Reference:
                    result = await ProcessingService.ConvertToReferenceAsync(_referenceDto);
                    break;

                case ProcessingDestination.SomedayMaybe:
                    result = await ProcessingService.ConvertToSomedayMaybeAsync(_somedayDto);
                    break;

                case ProcessingDestination.Trash:
                    result = await ProcessingService.DeleteInboxItemAsync(inboxItemId);
                    break;

                default:
                    _errorMessage = "Unknown destination";
                    _processing = false;
                    return;
            }

            if (result.Success)
            {
                // Push to undo stack (limit size)
                if (_undoStack.Count >= MaxUndoStackSize)
                {
                    // Remove oldest item by rebuilding stack
                    var items = _undoStack.ToArray().Reverse().Skip(1).ToList();
                    _undoStack.Clear();
                    foreach (var item in items) _undoStack.Push(item);
                }
                _undoStack.Push(new ProcessedItemRecord(
                    originalItem,
                    result.Outcome,
                    result.ResultingEntityId,
                    DateTime.UtcNow
                ));

                // Show undo toast
                _undoToastMessage = $"Processed: {originalItem.Title}";
                _undoToastExpiry = DateTime.UtcNow.AddSeconds(10);

                _processedCount++;
                await LoadNextItem();
            }
            else
            {
                _fieldErrors = result.ValidationErrors;
                // Show banner only for non-field-specific errors or as summary
                _errorMessage = result.HasValidationErrors && _fieldErrors.Count > 0
                    ? null  // Errors shown inline, no banner needed
                    : result.ErrorMessage;
            }
        }
        catch (Exception ex)
        {
            _fieldErrors = new();
            _errorMessage = $"Error: {ex.Message}";
        }
        finally
        {
            _processing = false;
        }
    }

    private async Task HandleUndo()
    {
        if (_undoStack.Count == 0)
        {
            _errorMessage = "Nothing to undo";
            return;
        }

        var record = _undoStack.Pop();
        _undoToastMessage = null; // Clear toast

        var restoredItem = await ProcessingService.UndoProcessingAsync(record);
        if (restoredItem != null)
        {
            // Reload to show the restored item
            _currentItem = restoredItem;
            _processedCount = Math.Max(0, _processedCount - 1);
            InitializeFormsFromCurrentItem();
            _undoToastMessage = $"Undid: {restoredItem.Title}";
            _undoToastExpiry = DateTime.UtcNow.AddSeconds(5);
        }
        else
        {
            _errorMessage = "Failed to undo processing";
        }
    }

    private void DismissUndoToast()
    {
        _undoToastMessage = null;
        _undoToastExpiry = null;
    }

    // === Display Helpers ===

    private string? GetContextDisplay(int id) =>
        _contexts.FirstOrDefault(c => c.Id == id) is { } ctx ? $"{ctx.Icon} {ctx.DisplayName}" : null;

    private string? GetProjectDisplay(int id) =>
        _projects.FirstOrDefault(p => p.Id == id)?.Title;

    private static string FormatTime(int minutes)
    {
        if (minutes < 60) return $"{minutes}min";
        if (minutes % 60 == 0) return $"{minutes / 60}h";
        return $"{minutes / 60}h {minutes % 60}m";
    }

    private static string FormatDate(DateTime date)
    {
        var today = DateTime.Today;
        if (date.Date == today) return "Today";
        if (date.Date == today.AddDays(1)) return "Tomorrow";
        var daysAway = (date.Date - today).Days;
        if (daysAway > 0 && daysAway < 7) return date.ToString("dddd");
        return date.ToString("MMM d");
    }

    private static string GetEnergyDisplay(EnergyLevel level) => level switch
    {
        EnergyLevel.Low => "🔋 Low",
        EnergyLevel.Medium => "⚡ Medium",
        EnergyLevel.High => "🔥 High",
        _ => level.ToString()
    };

    private static string GetPriorityClass(Priority priority) => priority switch
    {
        Priority.Low => "ir-priority-low",
        Priority.High => "ir-priority-high",
        Priority.Urgent => "ir-priority-urgent",
        _ => ""
    };

    private static DateTime GetNextWeekday(DateTime from, DayOfWeek dayOfWeek)
    {
        var daysUntil = ((int)dayOfWeek - (int)from.DayOfWeek + 7) % 7;
        if (daysUntil == 0) daysUntil = 7;
        return from.AddDays(daysUntil);
    }
}
