using System.ComponentModel.DataAnnotations.Schema;

namespace OpenGTD.Shared;

/// <summary>
/// Value object representing the origin/source of an item.
/// Used to track where items came from (URLs, external systems, etc.)
/// and maintain traceability even if the original inbox item is cleaned up.
/// </summary>
[ComplexType]
public record SourceMetadata
{
    /// <summary>
    /// Path to source file or URL where the item originated.
    /// </summary>
    public string? SourcePath { get; init; }

    /// <summary>
    /// External system identifier (e.g., email Message-ID, Outlook item ID).
    /// </summary>
    public string? ExternalId { get; init; }

    /// <summary>
    /// External system source (e.g., "IMAP:account@email.com", "Outlook").
    /// </summary>
    public string? ExternalSource { get; init; }

    /// <summary>
    /// Creates an empty SourceMetadata instance.
    /// </summary>
    public static SourceMetadata Empty => new();

    /// <summary>
    /// Returns true if any source tracking information is present.
    /// </summary>
    public bool HasSourceInfo =>
        !string.IsNullOrEmpty(SourcePath) ||
        !string.IsNullOrEmpty(ExternalId) ||
        !string.IsNullOrEmpty(ExternalSource);

    /// <summary>
    /// Creates a SourceMetadata from individual field values.
    /// Useful when copying from an inbox item during processing.
    /// </summary>
    public static SourceMetadata From(string? sourcePath, string? externalId, string? externalSource) =>
        new()
        {
            SourcePath = sourcePath,
            ExternalId = externalId,
            ExternalSource = externalSource
        };
}
