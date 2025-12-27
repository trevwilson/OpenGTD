using Fluxor;

namespace GTDApp.Features.Inbox.Store;

/// <summary>
/// Represents the state of the Inbox feature in the Fluxor store.
/// This state is immutable - all changes create new instances via 'with' expressions.
/// </summary>
[FeatureState]
public record InboxState
{
    /// <summary>
    /// The list of unprocessed inbox items.
    /// </summary>
    public IReadOnlyList<InboxItemDto> Items { get; init; } = Array.Empty<InboxItemDto>();

    /// <summary>
    /// The count of unprocessed items (may differ from Items.Count if not fully loaded).
    /// </summary>
    public int UnprocessedCount { get; init; }

    /// <summary>
    /// True while loading data from the server.
    /// </summary>
    public bool IsLoading { get; init; }

    /// <summary>
    /// True after the initial load has completed (prevents re-fetching on every component mount).
    /// </summary>
    public bool HasLoaded { get; init; }

    /// <summary>
    /// Error message if the last operation failed.
    /// </summary>
    public string? Error { get; init; }

    /// <summary>
    /// Required parameterless constructor for Fluxor.
    /// </summary>
    public InboxState() { }
}
