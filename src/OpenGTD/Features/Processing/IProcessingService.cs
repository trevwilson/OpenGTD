using OpenGTD.Features.Inbox;

namespace OpenGTD.Features.Processing;

/// <summary>
/// Service for processing inbox items into GTD outcomes (actions, projects, reference, someday/maybe).
/// </summary>
public interface IProcessingService
{
    /// <summary>
    /// Converts an inbox item to an action item and deletes the original inbox item.
    /// </summary>
    /// <param name="dto">Conversion details including inbox item ID and action properties.</param>
    /// <returns>Processing result with success status and resulting action item ID.</returns>
    Task<ProcessingResultDto> ConvertToActionAsync(ConvertToActionDto dto);

    /// <summary>
    /// Converts an inbox item to a project (with optional initial action) and deletes the original inbox item.
    /// </summary>
    /// <param name="dto">Conversion details including inbox item ID and project properties.</param>
    /// <returns>Processing result with success status and resulting project ID.</returns>
    Task<ProcessingResultDto> ConvertToProjectAsync(ConvertToProjectDto dto);

    /// <summary>
    /// Converts an inbox item to a someday/maybe item and deletes the original inbox item.
    /// </summary>
    /// <param name="dto">Conversion details including inbox item ID and someday/maybe properties.</param>
    /// <returns>Processing result with success status and resulting someday/maybe item ID.</returns>
    Task<ProcessingResultDto> ConvertToSomedayMaybeAsync(ConvertToSomedayMaybeDto dto);

    /// <summary>
    /// Converts an inbox item to reference material and deletes the original inbox item.
    /// </summary>
    /// <param name="dto">Conversion details including inbox item ID and reference properties.</param>
    /// <returns>Processing result with success status and resulting reference item ID.</returns>
    Task<ProcessingResultDto> ConvertToReferenceAsync(ConvertToReferenceDto dto);

    /// <summary>
    /// Deletes an inbox item without converting (used for non-actionable trash).
    /// </summary>
    /// <param name="inboxItemId">The inbox item ID to delete.</param>
    /// <returns>Processing result with success status.</returns>
    Task<ProcessingResultDto> DeleteInboxItemAsync(Guid inboxItemId);

    /// <summary>
    /// Undoes a processing operation by deleting the created entity and recreating the inbox item.
    /// </summary>
    /// <param name="record">The record of the processed item to undo.</param>
    /// <returns>The recreated inbox item, or null if undo failed.</returns>
    Task<InboxItem?> UndoProcessingAsync(ProcessedItemRecord record);
}
