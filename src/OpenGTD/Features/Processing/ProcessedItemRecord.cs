using OpenGTD.Features.Inbox;

namespace OpenGTD.Features.Processing;

/// <summary>
/// Record of a processed inbox item, used for undo functionality.
/// Stores enough information to reverse the processing operation.
/// </summary>
/// <param name="OriginalItem">The original inbox item data before processing. Used to recreate the inbox item on undo.</param>
/// <param name="Outcome">What the item was converted to.</param>
/// <param name="CreatedEntityId">The ID of the created entity (action, project, etc.). Null for Deleted outcome.</param>
/// <param name="ProcessedAt">When the item was processed. Used for undo timeout.</param>
public record ProcessedItemRecord(
    InboxItem OriginalItem,
    ProcessingOutcome Outcome,
    Guid? CreatedEntityId,
    DateTime ProcessedAt
);
