using GTDApp.Application.DTOs;
using GTDApp.Application.Interfaces;
using GTDApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GTDApp.Infrastructure.Services;

public class ContextService : IContextService
{
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly ILogger<ContextService> _logger;

    public ContextService(IDbContextFactory<GTDDbContext> contextFactory, ILogger<ContextService> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    public async Task<List<ContextDto>> GetActiveContextsAsync()
    {
        using var context = _contextFactory.CreateDbContext();
        return await context.Contexts
            .Where(c => c.IsActive)
            .OrderBy(c => c.SortOrder)
            .Select(c => new ContextDto
            {
                Id = c.Id,
                Name = c.Name,
                DisplayName = c.DisplayName,
                Description = c.Description,
                Icon = c.Icon,
                IsActive = c.IsActive,
                SortOrder = c.SortOrder
            })
            .ToListAsync();
    }
}
