using GTDApp.Features.Attachments;
using GTDApp.Shared.DragDrop;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace GTDApp.Features.Inbox.UI;

public partial class InboxDropZone : ComponentBase, IAsyncDisposable
{
    [Parameter]
    public EventCallback OnItemAdded { get; set; }

    [Parameter]
    public bool FullPage { get; set; }

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    [Inject]
    private IInboxService InboxService { get; set; } = default!;

    [Inject]
    private IFileStorageService FileStorageService { get; set; } = default!;

    [Inject]
    private IAttachmentService AttachmentService { get; set; } = default!;

    [Inject]
    private ILogger<InboxDropZone> Logger { get; set; } = default!;

    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;

    private DotNetObjectReference<InboxDropZone>? _dotNetRef;
    private bool _isDragOver;
    private bool _isOnProcessPage;
    private bool _isProcessing;
    private string? _message;
    private int _dragCounter;

    private string DropZoneId => FullPage ? "inbox-drop-fullpage" : "inbox-drop-standalone";

    private void HandleDragEnter(DragEventArgs e)
    {
        _dragCounter++;
        _isDragOver = true;
    }

    private void HandleDragLeave(DragEventArgs e)
    {
        _dragCounter--;
        if (_dragCounter <= 0)
        {
            _dragCounter = 0;
            _isDragOver = false;
        }
    }

    /// <summary>
    /// Called by JS when files/data are dropped. Uses unified drop handler.
    /// </summary>
    [JSInvokable]
    public async Task HandleDropData(DropDataDto dropData)
    {
        _isDragOver = false;
        _dragCounter = 0;
        _isProcessing = true;
        await InvokeAsync(StateHasChanged);

        try
        {
            if (dropData == null || !dropData.HasContent)
            {
                Logger.LogWarning("Drop contained no recognizable data");
                ShowMessage("No data found - try a different file", 2000);
                return;
            }

            await ProcessDropAsync(dropData);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error processing drop");
            ShowMessage("Error: " + ex.Message, 3000);
        }
        finally
        {
            _isProcessing = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task ProcessDropAsync(DropDataDto dropData)
    {
        var createDto = new CreateInboxItemDto();
        var filesToAttach = new List<DroppedFileDto>();

        switch (dropData.DetectedSource)
        {
            case DropSourceType.LocalFiles:
                createDto.Title = dropData.Files.Count == 1
                    ? dropData.Files[0].FileName
                    : $"{dropData.Files.Count} files";
                createDto.Type = InboxItemType.FileReference;
                filesToAttach = dropData.Files;
                break;

            case DropSourceType.GmailUrl:
            case DropSourceType.OutlookUrl:
                createDto.Title = "Email to review";
                createDto.SourcePath = dropData.PrimaryUrl;
                createDto.ExternalSource = dropData.DetectedSource == DropSourceType.GmailUrl ? "Gmail" : "Outlook";
                createDto.Type = InboxItemType.Email;
                break;

            case DropSourceType.WebUrl:
                createDto.Title = TruncateUrl(dropData.PrimaryUrl!);
                createDto.SourcePath = dropData.PrimaryUrl;
                createDto.Type = InboxItemType.Link;
                break;

            default:
                createDto.Title = TruncateText(dropData.PlainText) ?? "Dropped content";
                createDto.Description = dropData.PlainText;
                createDto.Type = InboxItemType.Note;
                filesToAttach = dropData.Files;
                break;
        }

        var inboxItem = await InboxService.CreateAsync(createDto);

        var savedFileCount = 0;
        var rejectedFiles = new List<string>();

        foreach (var file in filesToAttach)
        {
            // Check for files that exceeded the size limit
            if (!string.IsNullOrEmpty(file.Error))
            {
                Logger.LogWarning("Rejecting file {FileName} - {Error}", file.FileName, file.Error);
                rejectedFiles.Add(file.FileName);
                continue;
            }

            // Skip files without content (too large for inline transfer via SignalR)
            if (string.IsNullOrEmpty(file.ContentBase64))
            {
                Logger.LogWarning("Skipping file {FileName} - no content (file too large for SignalR transfer)", file.FileName);
                continue;
            }

            using var stream = file.GetContentStream();
            var storagePath = await FileStorageService.SaveFileAsync(stream, file.FileName, file.MimeType);

            await AttachmentService.CreateAsync(new CreateAttachmentDto
            {
                FileName = file.FileName,
                FilePath = storagePath,
                MimeType = file.MimeType,
                FileSize = file.Size,
                Type = AttachmentType.File,
                InboxItemId = inboxItem.Id
            });
            savedFileCount++;
        }

        string msg;
        if (rejectedFiles.Count > 0)
        {
            msg = rejectedFiles.Count == 1
                ? $"Added: {inboxItem.Title} ({rejectedFiles[0]} exceeds 512MB limit)"
                : $"Added: {inboxItem.Title} ({rejectedFiles.Count} files exceed 512MB limit)";
        }
        else if (savedFileCount > 1)
        {
            msg = $"Added: {inboxItem.Title} (+{savedFileCount} files)";
        }
        else if (savedFileCount == 0 && filesToAttach.Count > 0)
        {
            msg = $"Added: {inboxItem.Title} (file too large to store)";
        }
        else
        {
            msg = $"Added: {inboxItem.Title}";
        }

        ShowMessage(msg, 3000);

        // Notify parent that an item was added
        await OnItemAdded.InvokeAsync();
    }

    private static string TruncateText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null!;
        var firstLine = text.Split('\n')[0].Trim();
        return firstLine.Length > 50 ? firstLine[..47] + "..." : firstLine;
    }

    private static string TruncateUrl(string url)
    {
        try
        {
            var uri = new Uri(url);
            return uri.Host;
        }
        catch
        {
            return url.Length > 50 ? url[..47] + "..." : url;
        }
    }

    private void ShowMessage(string message, int durationMs)
    {
        _message = message;
        StateHasChanged();
        _ = ClearMessageAfterDelay(durationMs);
    }

    private async Task ClearMessageAfterDelay(int ms)
    {
        await Task.Delay(ms);
        _message = null;
        await InvokeAsync(StateHasChanged);
    }

    protected override void OnInitialized()
    {
        UpdateProcessPageState();
        NavigationManager.LocationChanged += OnLocationChanged;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && !_isOnProcessPage)
        {
            _dotNetRef = DotNetObjectReference.Create(this);
            await JS.InvokeVoidAsync("GTD.dropHandler.register", DropZoneId, _dotNetRef, new { filesOnly = false });
        }
    }

    private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        var wasOnProcessPage = _isOnProcessPage;
        UpdateProcessPageState();

        // Re-register/unregister when navigating to/from process page
        if (wasOnProcessPage != _isOnProcessPage)
        {
            _ = UpdateDropHandlerRegistration(wasOnProcessPage);
        }

        InvokeAsync(StateHasChanged);
    }

    private async Task UpdateDropHandlerRegistration(bool wasOnProcessPage)
    {
        if (_isOnProcessPage && !wasOnProcessPage)
        {
            // Navigated TO process page - unregister
            await JS.InvokeVoidAsync("GTD.dropHandler.unregister", DropZoneId);
        }
        else if (!_isOnProcessPage && wasOnProcessPage)
        {
            // Navigated FROM process page - re-register
            _dotNetRef ??= DotNetObjectReference.Create(this);
            await JS.InvokeVoidAsync("GTD.dropHandler.register", DropZoneId, _dotNetRef, new { filesOnly = false });
        }
    }

    private void UpdateProcessPageState()
    {
        var uri = new Uri(NavigationManager.Uri);
        _isOnProcessPage = uri.AbsolutePath.StartsWith("/process", StringComparison.OrdinalIgnoreCase);
    }

    public async ValueTask DisposeAsync()
    {
        NavigationManager.LocationChanged -= OnLocationChanged;

        if (_dotNetRef != null)
        {
            try { await JS.InvokeVoidAsync("GTD.dropHandler.unregister", DropZoneId); }
            catch (JSDisconnectedException) { }
            _dotNetRef.Dispose();
        }
        GC.SuppressFinalize(this);
    }
}
