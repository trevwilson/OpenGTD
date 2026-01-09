using GTDApp.Features.Inbox;

namespace GTDApp.Features.Processing;

public interface IProcessingService
{
    Task<ProcessingResultDto> ConvertToActionAsync(ConvertToActionDto dto);
    Task<ProcessingResultDto> ConvertToProjectAsync(ConvertToProjectDto dto);
    Task<ProcessingResultDto> ConvertToSomedayMaybeAsync(ConvertToSomedayMaybeDto dto);
    Task<ProcessingResultDto> ConvertToReferenceAsync(ConvertToReferenceDto dto);
    Task<ProcessingResultDto> DeleteInboxItemAsync(Guid inboxItemId);

    /// <summary>
    /// Undoes a processing operation by deleting the created entity and recreating the inbox item.
    /// </summary>
    /// <param name="record">The record of the processed item to undo.</param>
    /// <returns>The recreated inbox item, or null if undo failed.</returns>
    Task<InboxItemDto?> UndoProcessingAsync(ProcessedItemRecord record);
}
