using GTDApp.Application.DTOs;
using GTDApp.Domain.Enums;

namespace GTDApp.Application.Interfaces;

public interface IActionService
{
    Task<List<ActionItemDto>> GetNextActionsAsync();
    Task<List<ActionItemDto>> GetNextActionsAsync(ActionFilterDto filter);
    Task<List<ActionItemDto>> GetAllActionsAsync(ActionFilterDto filter);
    Task<ActionItemDto?> GetByIdAsync(int id);
    Task<ActionItemDto> CreateAsync(ActionItemDto dto);
    Task<ActionItemDto> UpdateAsync(int id, ActionItemDto dto);
    Task CompleteAsync(int id);
}
