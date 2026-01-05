using GTDApp.Features.Actions;
using GTDApp.Features.Attachments;
using GTDApp.Features.Contexts;
using GTDApp.Features.Inbox;
using GTDApp.Features.Projects;
using GTDApp.Shared;
using GTDApp.Shared.DragDrop;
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
    private bool _isEditingReferenceDescription;
    private string _referenceTagsInput = string.Empty;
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
    private IrRichSelect<PriorityOption, Priority>? _projectPrioritySelect;

    // Date picker component references for programmatic open
    private IrDatePicker? _dueDatePicker;
    private IrDatePicker? _startDatePicker;
    private IrDatePicker? _deadlinePicker;

    // Initial Action (within Project) component refs
    private IrRichSelect<ContextDto, int?>? _initContextSelect;
    private IrRichSelect<TimeOption, int?>? _initTimeSelect;
    private IrRichSelect<EnergyOption, EnergyLevel?>? _initEnergySelect;
    private IrRichSelect<PriorityOption, Priority?>? _initPrioritySelect;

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

    [Inject]
    private IAttachmentService AttachmentService { get; set; } = default!;

    [Inject]
    private IFileStorageService FileStorageService { get; set; } = default!;

    private List<AttachmentDto> _attachments = new();
    private bool _isDraggingOver;
    private int _dragCounter; // Track nested drag enter/leave events

    // Destinations that support attachments
    private bool SupportsAttachments => _selectedDestination is
        ProcessingDestination.Action or
        ProcessingDestination.Project or
        null; // Always allow before destination selected - attachments are on inbox item

    // Helper option types for simple dropdowns
    private record TimeOption(int Minutes, string Label);
    private record EnergyOption(EnergyLevel Level, string Label, string Icon);
    private record PriorityOption(Priority Value, string Label, string CssClass);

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
            await JS.InvokeVoidAsync("GTD.dropHandler.register", "process-drop-zone", _keyboardRef, new { filesOnly = true });
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_keyboardRef != null)
        {
            try { await JS.InvokeVoidAsync("GTD.dropHandler.unregister", "process-drop-zone"); } catch { }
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
        await ResetForNewItem();
    }

    private async Task LoadSpecificItem(int itemId)
    {
        _currentItem = await InboxService.GetByIdAsync(itemId);
        _totalCount = 1;
        await ResetForNewItem();
    }

    private async Task ResetForNewItem()
    {
        _errorMessage = null;
        _fieldErrors = new();
        _processing = false;
        _pendingProjectName = null;
        _activeDropdown = null;
        _attachments = new();

        if (_currentItem != null)
        {
            InitializeFormsFromCurrentItem();
            _attachments = await AttachmentService.GetByInboxItemIdAsync(_currentItem.Id);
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

    // === Reference Description Editing ===

    private async Task StartReferenceDescriptionEdit()
    {
        _isEditingReferenceDescription = true;
        StateHasChanged();
        await Task.Yield();
        await Task.Delay(50);
        await FocusElement("reference-description-input");
    }

    private void OnReferenceDescriptionKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Escape") _isEditingReferenceDescription = false;
    }

    private void OnReferenceTagsInput(ChangeEventArgs e)
    {
        _referenceTagsInput = e.Value?.ToString() ?? string.Empty;
        // Parse comma-separated tags into the DTO's list
        _referenceDto.Tags = _referenceTagsInput
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim())
            .Where(t => !string.IsNullOrEmpty(t))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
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
        if (_projectPrioritySelect != null) closeTasks.Add(_projectPrioritySelect.Close());
        if (_initContextSelect != null) closeTasks.Add(_initContextSelect.Close());
        if (_initTimeSelect != null) closeTasks.Add(_initTimeSelect.Close());
        if (_initEnergySelect != null) closeTasks.Add(_initEnergySelect.Close());
        if (_initPrioritySelect != null) closeTasks.Add(_initPrioritySelect.Close());
        await Task.WhenAll(closeTasks);

        // Close date pickers (synchronous)
        _dueDatePicker?.Close();
        _startDatePicker?.Close();
        _deadlinePicker?.Close();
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
                else if (_selectedDestination == ProcessingDestination.Reference)
                    await StartReferenceDescriptionEdit();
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

            // Date fields (U, S, L)
            case "Alt+U":
                if (_selectedDestination == ProcessingDestination.Action)
                    _dueDatePicker?.Toggle();
                StateHasChanged();
                return;

            case "Alt+S":
                if (_selectedDestination == ProcessingDestination.Action)
                    _startDatePicker?.Toggle();
                StateHasChanged();
                return;

            case "Alt+L":
                if (_selectedDestination == ProcessingDestination.Action)
                    _deadlinePicker?.Toggle();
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

            // R = Reference file path
            case "Alt+R":
                if (_selectedDestination == ProcessingDestination.Reference)
                    await FocusElement("reference-filepath-input");
                StateHasChanged();
                return;

            // G = taGs (for Reference)
            case "Alt+G":
                if (_selectedDestination == ProcessingDestination.Reference)
                    await FocusElement("reference-tags-input");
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
            _attachments = await AttachmentService.GetByInboxItemIdAsync(restoredItem.Id);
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

    private async Task HandleDeleteAttachment(AttachmentDto attachment)
    {
        await AttachmentService.DeleteAsync(attachment.Id);
        await ReloadAttachments();
    }

    private async Task ReloadAttachments()
    {
        if (_currentItem != null)
        {
            _attachments = await AttachmentService.GetByInboxItemIdAsync(_currentItem.Id);
            StateHasChanged();
        }
    }

    // === Drag-Drop Attachment Handling ===

    private void HandleDragEnter(DragEventArgs e)
    {
        _dragCounter++;
        _isDraggingOver = true;
    }

    private void HandleDragLeave(DragEventArgs e)
    {
        _dragCounter--;
        if (_dragCounter <= 0)
        {
            _dragCounter = 0;
            _isDraggingOver = false;
        }
    }

    [JSInvokable]
    public async Task HandleDroppedFiles(List<DroppedFileDto> files)
    {
        _isDraggingOver = false;
        _dragCounter = 0;

        if (_currentItem == null || files == null || files.Count == 0) return;

        // Process each file
        foreach (var file in files)
        {
            // Skip files with errors or no content
            if (!string.IsNullOrEmpty(file.Error) || string.IsNullOrEmpty(file.ContentBase64))
                continue;

            using var stream = file.GetContentStream();
            var storagePath = await FileStorageService.SaveFileAsync(stream, file.FileName, file.MimeType);

            await AttachmentService.CreateAsync(new CreateAttachmentDto
            {
                FileName = file.FileName,
                FilePath = storagePath,
                MimeType = file.MimeType,
                FileSize = file.Size,
                Type = AttachmentType.File,
                InboxItemId = _currentItem.Id
            });
        }

        await ReloadAttachments();
        StateHasChanged();
    }

}
