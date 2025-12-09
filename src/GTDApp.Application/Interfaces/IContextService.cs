using GTDApp.Application.DTOs;

namespace GTDApp.Application.Interfaces;

public interface IContextService
{
    Task<List<ContextDto>> GetActiveContextsAsync();
}
