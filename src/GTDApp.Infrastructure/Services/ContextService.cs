using GTDApp.Application.Interfaces;
using GTDApp.Domain.Entities;
using GTDApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GTDApp.Infrastructure.Services;

public class ContextService : IContextService
{
    private readonly GTDDbContext _context;

    public ContextService(GTDDbContext context)
    {
        _context = context;
    }

    public async Task<List<Context>> GetActiveContextsAsync()
    {
        return await _context.Contexts
            .Where(c => c.IsActive)
            .OrderBy(c => c.SortOrder)
            .ToListAsync();
    }
}
