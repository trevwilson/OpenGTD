using GTDApp.Application.DTOs;
using GTDApp.Application.Interfaces;
using GTDApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GTDApp.Infrastructure.Services;

public class SomedayMaybeService : ISomedayMaybeService
{
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly ILogger<SomedayMaybeService> _logger;

    public SomedayMaybeService(IDbContextFactory<GTDDbContext> contextFactory, ILogger<SomedayMaybeService> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    public async Task<List<SomedayMaybeItemDto>> GetAllAsync(string? category = null)
    {
        using var context = _contextFactory.CreateDbContext();
        
        var query = context.SomedayMaybeItems.AsQueryable();
        
        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(s => s.Category == category);
        }
        
        return await query
            .OrderBy(s => s.Category ?? "zzz") // Items without category go to the end
            .ThenBy(s => s.ReviewDate ?? DateTime.MaxValue) // Items without review date go to the end
            .ThenBy(s => s.CreatedAt)
            .Select(s => new SomedayMaybeItemDto
            {
                Id = s.Id,
                Title = s.Title,
                Description = s.Description,
                Category = s.Category,
                ReviewDate = s.ReviewDate,
                CreatedAt = s.CreatedAt,
                ModifiedAt = s.ModifiedAt
            })
            .ToListAsync();
    }

    public async Task<List<string>> GetCategoriesAsync()
    {
        using var context = _contextFactory.CreateDbContext();
        
        return await context.SomedayMaybeItems
            .Where(s => s.Category != null && s.Category != string.Empty)
            .Select(s => s.Category!)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();
    }

    public async Task<List<SomedayMaybeItemDto>> GetItemsDueForReviewAsync()
    {
        using var context = _contextFactory.CreateDbContext();
        var today = DateTime.UtcNow.Date;
        
        return await context.SomedayMaybeItems
            .Where(s => s.ReviewDate != null && s.ReviewDate.Value.Date <= today)
            .OrderBy(s => s.ReviewDate)
            .ThenBy(s => s.CreatedAt)
            .Select(s => new SomedayMaybeItemDto
            {
                Id = s.Id,
                Title = s.Title,
                Description = s.Description,
                Category = s.Category,
                ReviewDate = s.ReviewDate,
                CreatedAt = s.CreatedAt,
                ModifiedAt = s.ModifiedAt
            })
            .ToListAsync();
    }

    public async Task<SomedayMaybeItemDto?> GetByIdAsync(int id)
    {
        using var context = _contextFactory.CreateDbContext();
        
        var item = await context.SomedayMaybeItems.FindAsync(id);
        if (item == null)
        {
            return null;
        }
        
        return new SomedayMaybeItemDto
        {
            Id = item.Id,
            Title = item.Title,
            Description = item.Description,
            Category = item.Category,
            ReviewDate = item.ReviewDate,
            CreatedAt = item.CreatedAt,
            ModifiedAt = item.ModifiedAt
        };
    }
}

