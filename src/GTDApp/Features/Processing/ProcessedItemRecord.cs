using GTDApp.Features.Inbox;

namespace GTDApp.Features.Processing;

/// <summary>
/// Record of a processed inbox item, used for undo functionality.
/// Stores enough information to reverse the processing operation.
/// </summary>
public record ProcessedItemRecord(
    /// <summary>
    /// The original inbox item data before processing.
    /// Used to recreate the inbox item on undo.
    /// </summary>
    InboxItemDto OriginalItem,

    /// <summary>
    /// What the item was converted to.
    /// </summary>
    ProcessingOutcome Outcome,

    /// <summary>
    /// The ID of the created entity (action, project, etc.).
    /// Null for Deleted outcome.
    /// </summary>
    Guid? CreatedEntityId,

    /// <summary>
    /// When the item was processed. Used for undo timeout.
    /// </summary>
    DateTime ProcessedAt
);
