namespace OpenGTD.Shared.DragDrop;

/// <summary>
/// Data received from a drop or paste operation.
/// Populated by JavaScript interop from DataTransfer/ClipboardData.
/// </summary>
public class DropDataDto
{
    /// <summary>
    /// Files included in the drop/paste operation.
    /// </summary>
    public List<DroppedFileDto> Files { get; set; } = new();

    /// <summary>
    /// Plain text content from the clipboard/drop.
    /// </summary>
    public string? PlainText { get; set; }

    /// <summary>
    /// HTML content from the clipboard/drop (for rich text).
    /// </summary>
    public string? HtmlContent { get; set; }

    /// <summary>
    /// URLs extracted from the drop data.
    /// </summary>
    public List<string> Urls { get; set; } = new();

    /// <summary>
    /// Detected source type based on content analysis.
    /// </summary>
    public DropSourceType DetectedSource { get; set; } = DropSourceType.Unknown;

    /// <summary>
    /// Whether this drop contains any meaningful data.
    /// </summary>
    public bool HasContent =>
        Files.Count > 0 ||
        Urls.Count > 0 ||
        !string.IsNullOrWhiteSpace(PlainText);

    /// <summary>
    /// Gets the primary URL if any URLs are present.
    /// </summary>
    public string? PrimaryUrl => Urls.FirstOrDefault();
}

/// <summary>
/// A file included in a drop/paste operation.
/// </summary>
public class DroppedFileDto
{
    /// <summary>
    /// Original filename.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// MIME type of the file.
    /// </summary>
    public string MimeType { get; set; } = "application/octet-stream";

    /// <summary>
    /// File size in bytes.
    /// </summary>
    public long Size { get; set; }

    /// <summary>
    /// Base64-encoded file content.
    /// </summary>
    public string ContentBase64 { get; set; } = string.Empty;

    /// <summary>
    /// Error message if the file couldn't be processed (e.g., exceeds size limit).
    /// </summary>
    public string? Error { get; set; }

    /// <summary>
    /// Gets the file content as a byte array.
    /// </summary>
    public byte[] GetContentBytes() =>
        string.IsNullOrEmpty(ContentBase64)
            ? Array.Empty<byte>()
            : Convert.FromBase64String(ContentBase64);

    /// <summary>
    /// Gets a stream for the file content.
    /// </summary>
    public Stream GetContentStream() =>
        new MemoryStream(GetContentBytes());
}

/// <summary>
/// Detected source type of dropped/pasted content.
/// </summary>
public enum DropSourceType
{
    /// <summary>
    /// Source could not be determined.
    /// </summary>
    Unknown,

    /// <summary>
    /// Files dropped from local filesystem (e.g., Windows Explorer).
    /// </summary>
    LocalFiles,

    /// <summary>
    /// URL from Gmail (mail.google.com).
    /// </summary>
    GmailUrl,

    /// <summary>
    /// URL from Outlook/Office 365.
    /// </summary>
    OutlookUrl,

    /// <summary>
    /// Generic web URL.
    /// </summary>
    WebUrl,

    /// <summary>
    /// Plain text content.
    /// </summary>
    PlainText,

    /// <summary>
    /// Rich text with HTML formatting.
    /// </summary>
    RichText
}
