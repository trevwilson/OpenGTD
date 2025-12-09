using GTDApp.Application.DTOs;

namespace GTDApp.Application.Interfaces;

public interface IProcessingService
{
    Task<ProcessingResultDto> ConvertToActionAsync(ConvertToActionDto dto);
    Task<ProcessingResultDto> ConvertToProjectAsync(ConvertToProjectDto dto);
    Task<ProcessingResultDto> ConvertToSomedayMaybeAsync(ConvertToSomedayMaybeDto dto);
    Task<ProcessingResultDto> ConvertToReferenceAsync(ConvertToReferenceDto dto);
    Task<ProcessingResultDto> DeleteInboxItemAsync(int inboxItemId);
}
