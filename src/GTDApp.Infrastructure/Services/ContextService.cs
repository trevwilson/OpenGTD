using GTDApp.Application.DTOs;
using GTDApp.Application.Interfaces;
using GTDApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GTDApp.Infrastructure.Services;

public class ContextService : IContextService
{
    private readonly GTDDbContext _context;
    private readonly ILogger<ContextService> _logger;

    public ContextService(GTDDbContext context, ILogger<ContextService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<ContextDto>> GetActiveContextsAsync()
    {
        return await _context.Contexts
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
