namespace GTDApp.Features.Contexts;

public interface IContextService
{
    event Func<Task>? OnChange;
    Task<List<ContextDto>> GetActiveContextsAsync();
    Task<List<ContextDto>> GetAllAsync();
    Task<ContextDto?> GetByIdAsync(Guid id);
    Task<ContextDto> CreateAsync(CreateContextDto dto);
    Task<ContextDto> UpdateAsync(Guid id, UpdateContextDto dto);
    Task DeleteAsync(Guid id);
}
