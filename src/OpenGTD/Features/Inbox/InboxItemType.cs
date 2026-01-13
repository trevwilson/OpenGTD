namespace OpenGTD.Features.Inbox;

/// <summary>
/// Type of inbox item based on its source.
/// </summary>
public enum InboxItemType
{
    /// <summary>
    /// Plain text note captured directly.
    /// </summary>
    Note = 0,

    /// <summary>
    /// Reference to an external file.
    /// </summary>
    FileReference = 1,

    /// <summary>
    /// URL/web link.
    /// </summary>
    Link = 2,

    /// <summary>
    /// Email reference (for future IMAP integration).
    /// </summary>
    Email = 3
}
