using GTDApp.Features.Attachments;
using GTDApp.Shared.DragDrop;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace GTDApp.Features.Inbox.UI;

public partial class InboxDropZone : ComponentBase, IDisposable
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

    private bool _isDragOver;
    private bool _isOnProcessPage;
    private bool _isProcessing;
    private string? _message;
    private int _dragCounter;

    private void HandleDragEnter(DragEventArgs e)
    {
        _dragCounter++;
        _isDragOver = true;
    }

    private void HandleDragOver(DragEventArgs e)
    {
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

    private async Task HandleDrop(DragEventArgs e)
    {
        _isDragOver = false;
        _dragCounter = 0;
        _isProcessing = true;
        StateHasChanged();

        try
        {
            // Use JS to get the drop data
            var dropData = await JS.InvokeAsync<DropDataDto>("GTD.inboxDrop.getDropData");

            if (dropData == null)
            {
                Logger.LogWarning("Drop returned null - timing issue?");
                ShowMessage("Drop failed - please try again", 2000);
                return;
            }

            if (!dropData.HasContent)
            {
                Logger.LogWarning("Drop contained no recognizable data: Files={FileCount}, Text={HasText}, Urls={UrlCount}",
                    dropData.Files?.Count ?? 0,
                    !string.IsNullOrEmpty(dropData.PlainText),
                    dropData.Urls?.Count ?? 0);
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
            StateHasChanged();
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

    private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        UpdateProcessPageState();
        InvokeAsync(StateHasChanged);
    }

    private void UpdateProcessPageState()
    {
        var uri = new Uri(NavigationManager.Uri);
        _isOnProcessPage = uri.AbsolutePath.StartsWith("/process", StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose()
    {
        NavigationManager.LocationChanged -= OnLocationChanged;
    }
}
