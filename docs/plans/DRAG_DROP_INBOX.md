# Drag-and-Drop Inbox Capture - Implementation Plan

## Implementation Status (Updated 2025-12-11)

### ✅ Completed

| Phase | Item | Files |
|-------|------|-------|
| 1.1 | JavaScript Interop Module | `wwwroot/js/dragdrop.js` |
| 1.2 | File Storage Service | `Features/Attachments/IFileStorageService.cs`, `LocalFileStorageService.cs` |
| 1.3 | Drop Data DTOs | `Shared/DragDrop/DropDataDto.cs` |
| 2.x | Global Drop Zone | `Web/Components/Layout/MainLayout.razor` |
| 5.x | Paste Support | Integrated in `MainLayout.razor` and `dragdrop.js` |
| 6.x | Visual Feedback CSS | `wwwroot/app.css` |
| - | Attachment Service | `Features/Attachments/IAttachmentService.cs`, `AttachmentService.cs` |
| - | Extended Inbox Service | `Features/Inbox/CreateInboxItemDto.cs`, updated `IInboxService.cs` |

### 🔲 Not Started

| Phase | Item | Notes |
|-------|------|-------|
| 3.x | DropTarget Component | Reusable component for projects/actions |
| 4.x | Processing Page Integration | Smart drop behavior based on context |
| - | Unit Tests | Tests for new services |

### Key Implementation Notes

- Files stored in `{LocalApplicationData}/OpenGTD/attachments/` organized by `YYYY/MM/guid_filename`
- Source detection includes: LocalFiles, GmailUrl, OutlookUrl, WebUrl, PlainText, RichText
- Multiple files dropped together → single inbox item with multiple attachments
- Toast notifications provide user feedback
- All 133 existing tests still pass

### Branch

Work is on `feature/drag-drop-inbox` branch with 2 commits:
1. `f03c502` - Add drag-and-drop inbox capture implementation plan
2. `dc28895` - Implement global drag-and-drop inbox capture

---

## Overview

Implement app-wide drag-and-drop to enable frictionless inbox capture. The entire app window acts as a drop zone for creating inbox items, with specific areas (projects, actions) acting as higher-priority drop targets for attachments.

## Goals

1. Drop files anywhere → Create inbox item with attachments
2. Drop onto specific project/action → Attach files to that entity
3. Clear visual feedback showing what will happen
4. Paste detection for URLs (especially Gmail) and text content
5. Smart behavior on Processing page (add to queue or immediate processing)

---

## Phase 1: Core Infrastructure

### 1.1 JavaScript Interop Module

Create `wwwroot/js/dragdrop.js` for DataTransfer access (Blazor can't directly access all DataTransfer properties).

```javascript
// Responsibilities:
// - Extract file data from DataTransfer
// - Extract text/URL data from DataTransfer
// - Detect data types (files, text/plain, text/uri-list, text/html)
// - Handle paste events similarly
```

**Key functions:**
- `getDropData(event)` → Returns `{ files: [], text: string, html: string, urls: string[] }`
- `initGlobalDropZone(dotNetRef)` → Sets up document-level handlers
- `initTargetDropZone(element, dotNetRef, targetId)` → Sets up specific drop targets

### 1.2 File Storage Service

Create `Features/Attachments/IFileStorageService.cs`:

```csharp
public interface IFileStorageService
{
    Task<string> SaveFileAsync(Stream content, string fileName, string mimeType);
    Task<Stream> GetFileAsync(string storagePath);
    Task DeleteFileAsync(string storagePath);
    string GetStoragePath(string fileName); // Generate unique path
}
```

Initial implementation: `LocalFileStorageService` storing in `{AppData}/OpenGTD/attachments/`

Future implementations: Azure Blob, S3, etc.

### 1.3 Drop Data DTO

```csharp
public class DropDataDto
{
    public List<DroppedFileDto> Files { get; set; } = new();
    public string? PlainText { get; set; }
    public string? HtmlContent { get; set; }
    public List<string> Urls { get; set; } = new();
    public DropSourceType DetectedSource { get; set; }
}

public class DroppedFileDto
{
    public string FileName { get; set; }
    public string MimeType { get; set; }
    public long Size { get; set; }
    public byte[] Content { get; set; } // For small files; stream for large
}

public enum DropSourceType
{
    Unknown,
    LocalFiles,
    GmailUrl,
    WebUrl,
    PlainText,
    RichText
}
```

---

## Phase 2: Global Drop Zone

### 2.1 MainLayout.razor Changes

Wrap entire app in drop zone container:

```razor
<div class="global-drop-zone @(_isDragOver ? "drag-active" : "")"
     @ondragover="HandleDragOver"
     @ondragover:preventDefault
     @ondragleave="HandleDragLeave"
     @ondrop="HandleGlobalDrop"
     @ondrop:preventDefault>

    @* Existing layout content *@
    <div class="page">...</div>

    @* Drop overlay - shows during drag *@
    @if (_isDragOver && !_isOverSpecificTarget)
    {
        <div class="drop-overlay drop-overlay-inbox">
            <div class="drop-message">
                <span class="drop-icon">📥</span>
                <span>Drop to add to Inbox</span>
            </div>
        </div>
    }
</div>
```

### 2.2 Drop Handler Logic

```csharp
private async Task HandleGlobalDrop(DragEventArgs e)
{
    // JS interop to get full drop data
    var dropData = await JS.InvokeAsync<DropDataDto>("GTD.dragdrop.getDropData", e);

    // Create inbox item based on content
    var inboxItem = await CreateInboxItemFromDrop(dropData);

    // Show toast notification
    ToastService.ShowSuccess($"Added to inbox: {inboxItem.Title}");

    _isDragOver = false;
}
```

### 2.3 Inbox Item Creation Logic

```csharp
private async Task<InboxItemDto> CreateInboxItemFromDrop(DropDataDto dropData)
{
    var createDto = new CreateInboxItemDto();

    switch (dropData.DetectedSource)
    {
        case DropSourceType.LocalFiles:
            // Multiple files → one inbox item with attachments
            createDto.Title = dropData.Files.Count == 1
                ? dropData.Files[0].FileName
                : $"{dropData.Files.Count} files";
            createDto.Type = InboxItemType.FileReference;
            break;

        case DropSourceType.GmailUrl:
            // Extract subject from URL if possible, or use generic title
            createDto.Title = "Email to review";
            createDto.SourcePath = dropData.Urls.First();
            createDto.ExternalSource = "Gmail";
            createDto.Type = InboxItemType.Link;
            break;

        case DropSourceType.WebUrl:
            createDto.Title = ExtractTitleFromUrl(dropData.Urls.First());
            createDto.SourcePath = dropData.Urls.First();
            createDto.Type = InboxItemType.Link;
            break;

        case DropSourceType.PlainText:
        case DropSourceType.RichText:
            createDto.Title = ExtractTitleFromText(dropData.PlainText);
            createDto.Description = dropData.PlainText;
            createDto.Type = InboxItemType.Note;
            break;
    }

    var inboxItem = await InboxService.CreateAsync(createDto);

    // Save and attach files
    foreach (var file in dropData.Files)
    {
        var storagePath = await FileStorageService.SaveFileAsync(
            new MemoryStream(file.Content),
            file.FileName,
            file.MimeType);

        await AttachmentService.CreateAsync(new CreateAttachmentDto
        {
            FileName = file.FileName,
            FilePath = storagePath,
            MimeType = file.MimeType,
            FileSize = file.Size,
            InboxItemId = inboxItem.Id
        });
    }

    return inboxItem;
}
```

---

## Phase 3: Specific Drop Targets

### 3.1 DropTarget Component

Create reusable component for project cards, action items, etc:

```razor
@* Components/Shared/DropTarget.razor *@
<div class="drop-target @(_isDragOver ? "drop-target-active" : "")"
     @ondragover="HandleDragOver"
     @ondragover:preventDefault
     @ondragover:stopPropagation
     @ondragleave="HandleDragLeave"
     @ondrop="HandleDrop"
     @ondrop:preventDefault
     @ondrop:stopPropagation>

    @ChildContent

    @if (_isDragOver)
    {
        <div class="drop-target-overlay">
            <span>@DropMessage</span>
        </div>
    }
</div>

@code {
    [Parameter] public RenderFragment ChildContent { get; set; }
    [Parameter] public string DropMessage { get; set; } = "Drop to attach";
    [Parameter] public EventCallback<DropDataDto> OnDrop { get; set; }
    // ...
}
```

### 3.2 Usage in Project/Action Views

```razor
@* In ProjectCard.razor or similar *@
<DropTarget DropMessage="Attach to @Project.Title" OnDrop="HandleAttachment">
    <div class="project-card">
        @* existing project card content *@
    </div>
</DropTarget>

@code {
    private async Task HandleAttachment(DropDataDto dropData)
    {
        foreach (var file in dropData.Files)
        {
            var storagePath = await FileStorageService.SaveFileAsync(...);
            await AttachmentService.CreateAsync(new CreateAttachmentDto
            {
                FileName = file.FileName,
                FilePath = storagePath,
                ProjectId = Project.Id  // Attach to project, not inbox
            });
        }
        ToastService.ShowSuccess($"Attached {dropData.Files.Count} file(s) to {Project.Title}");
    }
}
```

---

## Phase 4: Processing Page Integration

### 4.1 Smart Drop Behavior

On the Processing page:
- If dropped **onto** the item being processed → Attach to that item
- If dropped elsewhere → Add to inbox (appears at end of queue)
- If queue is empty → Create inbox item AND immediately show for processing

```csharp
// In ProcessingPage.razor
private async Task HandleGlobalDropOnProcessingPage(DropDataDto dropData)
{
    var inboxItem = await CreateInboxItemFromDrop(dropData);

    if (_currentProcessingItem == null)
    {
        // Nothing being processed - show this one immediately
        await LoadItemForProcessing(inboxItem.Id);
        ToastService.ShowInfo("Ready to process dropped item");
    }
    else
    {
        // Add to queue
        ToastService.ShowSuccess($"Added to processing queue: {inboxItem.Title}");
    }
}
```

---

## Phase 5: Paste Support

### 5.1 Global Paste Handler

Detect Ctrl+V / Cmd+V anywhere in app (when not in an input field):

```javascript
// In dragdrop.js
document.addEventListener('paste', (e) => {
    // Don't intercept if user is in a text input
    if (e.target.tagName === 'INPUT' || e.target.tagName === 'TEXTAREA') {
        return;
    }

    const data = {
        text: e.clipboardData.getData('text/plain'),
        html: e.clipboardData.getData('text/html'),
        urls: extractUrls(e.clipboardData.getData('text/plain')),
        files: Array.from(e.clipboardData.files)
    };

    dotNetRef.invokeMethodAsync('HandlePaste', data);
});
```

### 5.2 URL Detection Patterns

```csharp
public static class UrlDetector
{
    public static DropSourceType DetectSource(string url)
    {
        if (string.IsNullOrEmpty(url)) return DropSourceType.Unknown;

        // Gmail: https://mail.google.com/mail/u/0/#inbox/FMfcgz...
        if (url.Contains("mail.google.com/mail"))
            return DropSourceType.GmailUrl;

        // Generic web URL
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return DropSourceType.WebUrl;

        return DropSourceType.Unknown;
    }
}
```

---

## Phase 6: Visual Feedback & CSS

### 6.1 Drop Zone Styles

```css
/* Global drop zone */
.global-drop-zone {
    min-height: 100vh;
    position: relative;
}

.global-drop-zone.drag-active {
    /* Subtle border or background change */
}

/* Full-screen overlay during drag */
.drop-overlay {
    position: fixed;
    inset: 0;
    display: flex;
    align-items: center;
    justify-content: center;
    z-index: 1000;
    pointer-events: none;
}

.drop-overlay-inbox {
    background: rgba(59, 130, 246, 0.1); /* Blue tint */
    border: 3px dashed rgba(59, 130, 246, 0.5);
}

.drop-message {
    background: white;
    padding: 2rem 3rem;
    border-radius: 12px;
    box-shadow: 0 4px 20px rgba(0,0,0,0.15);
    font-size: 1.25rem;
    display: flex;
    align-items: center;
    gap: 1rem;
}

/* Specific drop targets */
.drop-target {
    position: relative;
    transition: all 0.15s ease;
}

.drop-target-active {
    outline: 2px solid #22c55e; /* Green for attachments */
    outline-offset: 2px;
}

.drop-target-overlay {
    position: absolute;
    inset: 0;
    background: rgba(34, 197, 94, 0.15);
    display: flex;
    align-items: center;
    justify-content: center;
    border-radius: inherit;
    font-weight: 500;
    color: #166534;
}
```

---

## Implementation Order

1. **Phase 1**: Core infrastructure (JS interop, file storage service, DTOs)
2. **Phase 2**: Global drop zone for files → inbox items
3. **Phase 5**: Paste support (quick win, shares infrastructure)
4. **Phase 3**: Specific drop targets (projects, actions)
5. **Phase 4**: Processing page integration
6. **Phase 6**: Polish visual feedback

---

## Testing Considerations

- Test with single file, multiple files, large files
- Test drag from Explorer, drag from desktop, drag from other apps
- Test paste text, paste URLs, paste from Gmail URL bar
- Test nested drop zones (ensure inner targets take priority)
- Test on Processing page with empty queue vs active processing
- Test file storage cleanup on inbox item deletion

---

## Future Enhancements

- Drag from other browsers/apps that expose text/html
- Image paste (screenshots) → auto-save as attachment
- Bookmarklet for one-click Gmail capture
- Browser extension for richer Gmail integration
- Drag email .eml files (Outlook export)
- Progress indicator for large file uploads
