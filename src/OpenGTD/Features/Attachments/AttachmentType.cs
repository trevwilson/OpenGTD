namespace OpenGTD.Features.Attachments;

/// <summary>
/// Type of attachment.
/// </summary>
public enum AttachmentType
{
    /// <summary>
    /// Reference to a local file.
    /// </summary>
    File = 0,

    /// <summary>
    /// URL/web link.
    /// </summary>
    Link = 1,

    /// <summary>
    /// Email reference (for future integration).
    /// </summary>
    Email = 2
}
