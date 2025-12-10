using GTDApp.Application.DTOs;

namespace GTDApp.Application.Interfaces;

public interface IContextService
{
    Task<List<ContextDto>> GetActiveContextsAsync();
    Task<List<ContextDto>> GetAllAsync();
    Task<ContextDto?> GetByIdAsync(int id);
    Task<ContextDto> CreateAsync(CreateContextDto dto);
    Task<ContextDto> UpdateAsync(int id, UpdateContextDto dto);
    Task DeleteAsync(int id);
    Task ReorderAsync(List<int> contextIds);
}
