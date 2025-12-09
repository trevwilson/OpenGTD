using GTDApp.Domain.Entities;

namespace GTDApp.Application.Interfaces;

public interface IContextService
{
    Task<List<Context>> GetActiveContextsAsync();
}
