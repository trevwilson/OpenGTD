using GTDApp.Shared.Exceptions;
using GTDApp.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GTDApp.Features.Reference;

public class ReferenceService : IReferenceService
{
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly ILogger<ReferenceService> _logger;

    public event Func<Task>? OnChange;

    public ReferenceService(
        IDbContextFactory<GTDDbContext> contextFactory,
        ILogger<ReferenceService> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    private async Task NotifyChangeAsync()
    {
        if (OnChange != null)
        {
            await OnChange.Invoke();
        }
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1862:Use the 'StringComparison' method overloads to perform case-insensitive string comparisons", Justification = "EFCore query")]
    public async Task<List<ReferenceItemDto>> GetAllAsync(string? tagFilter = null, string? searchText = null)
    {
        using var context = _contextFactory.CreateDbContext();

        var query = context.ReferenceItems
            .Include(r => r.ReferenceTags)
                .ThenInclude(rt => rt.Tag)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(tagFilter))
        {
            query = query.Where(r => r.ReferenceTags.Any(rt => rt.Tag.Name == tagFilter));
        }

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            // Note: ToLower() prevents index usage (full table scan). At scale, consider:
            // - Column-level COLLATE NOCASE (but SQLite COLLATE doesn't work with LIKE/Contains)
            // - Full-text search index
            // - Application-side filtering after indexed date-range query
            // For now, acceptable for low-thousands of reference items.
            var search = searchText.ToLower();
            query = query.Where(r =>
                r.Title.ToLower().Contains(search) ||
                (r.Description != null && r.Description.ToLower().Contains(search)) ||
                r.ReferenceTags.Any(rt => rt.Tag.Name.ToLower().Contains(search)));
        }

        return await query
            .OrderByDescending(r => r.ModifiedAt ?? r.CreatedAt)
            .Select(r => new ReferenceItemDto
            {
                Id = r.Id,
                Title = r.Title,
                Description = r.Description,
                Url = r.FilePath,
                Tags = r.ReferenceTags.Select(rt => rt.Tag.Name).OrderBy(n => n).ToList(),
                SourceDescription = FormatSource(r.Source.ExternalSource, r.Source.SourcePath),
                CreatedAt = r.CreatedAt,
                ModifiedAt = r.ModifiedAt
            })
            .ToListAsync();
    }

    public async Task<ReferenceItemDto?> GetByIdAsync(Guid id)
    {
        using var context = _contextFactory.CreateDbContext();

        var item = await context.ReferenceItems
            .Include(r => r.ReferenceTags)
                .ThenInclude(rt => rt.Tag)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (item == null)
        {
            return null;
        }

        return new ReferenceItemDto
        {
            Id = item.Id,
            Title = item.Title,
            Description = item.Description,
            Url = item.FilePath,
            Tags = item.ReferenceTags.Select(rt => rt.Tag.Name).OrderBy(n => n).ToList(),
            SourceDescription = FormatSource(item.Source.ExternalSource, item.Source.SourcePath),
            CreatedAt = item.CreatedAt,
            ModifiedAt = item.ModifiedAt
        };
    }

    public async Task<ReferenceItemDto> CreateAsync(UpdateReferenceItemDto dto)
    {
        using var context = _contextFactory.CreateDbContext();

        var item = new ReferenceItem
        {
            Title = dto.Title,
            Description = dto.Description,
            FilePath = dto.Url
        };

        context.ReferenceItems.Add(item);
        await context.SaveChangesAsync();

        // Handle tags
        await SyncTagsAsync(context, item.Id, dto.Tags);

        _logger.LogInformation("Created reference item with ID {ItemId}", item.Id);

        await NotifyChangeAsync();

        return (await GetByIdAsync(item.Id))!;
    }

    public async Task<ReferenceItemDto> UpdateAsync(Guid id, UpdateReferenceItemDto dto)
    {
        using var context = _contextFactory.CreateDbContext();
        var item = await context.ReferenceItems.FindAsync(id);
        if (item == null)
        {
            throw new EntityNotFoundException("ReferenceItem", id);
        }

        item.Title = dto.Title;
        item.Description = dto.Description;
        item.FilePath = dto.Url;

        await context.SaveChangesAsync();

        // Handle tags
        await SyncTagsAsync(context, id, dto.Tags);

        _logger.LogInformation("Updated reference item with ID {ItemId}", id);

        await NotifyChangeAsync();

        return (await GetByIdAsync(id))!;
    }

    public async Task DeleteAsync(Guid id)
    {
        using var context = _contextFactory.CreateDbContext();
        var item = await context.ReferenceItems.FindAsync(id);
        if (item == null)
        {
            throw new EntityNotFoundException("ReferenceItem", id);
        }

        // Delete reference tags first
        var referenceTags = await context.ReferenceTags
            .Where(rt => rt.ReferenceItemId == id)
            .ToListAsync();
        context.ReferenceTags.RemoveRange(referenceTags);

        context.ReferenceItems.Remove(item);
        await context.SaveChangesAsync();

        _logger.LogInformation("Deleted reference item with ID {ItemId} and title {Title}", id, item.Title);

        await NotifyChangeAsync();
    }

    public async Task<List<TagDto>> GetAllTagsAsync()
    {
        using var context = _contextFactory.CreateDbContext();

        return await context.Tags
            .Select(t => new TagDto
            {
                Id = t.Id,
                Name = t.Name,
                Description = t.Description,
                ReferenceCount = t.ReferenceTags.Count
            })
            .OrderBy(t => t.Name)
            .ToListAsync();
    }

    /// <summary>
    /// Syncs tags for a reference item - creates new tags as needed, removes old associations.
    /// Uses same pattern as ProcessingService for consistency.
    /// </summary>
    private static async Task SyncTagsAsync(GTDDbContext context, Guid referenceItemId, List<string> tagNames)
    {
        // Remove existing tag associations
        var existingReferenceTags = await context.ReferenceTags
            .Where(rt => rt.ReferenceItemId == referenceItemId)
            .ToListAsync();
        context.ReferenceTags.RemoveRange(existingReferenceTags);

        if (tagNames.Count == 0)
        {
            await context.SaveChangesAsync();
            return;
        }

        // Normalize tag names (trim, lowercase for comparison)
        var normalizedNames = tagNames
            .Select(t => t.Trim())
            .Where(t => !string.IsNullOrEmpty(t))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Get existing tags
        var existingTags = await context.Tags
            .Where(t => normalizedNames.Contains(t.Name))
            .ToListAsync();

        var existingTagNames = existingTags.Select(t => t.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var newTagNames = normalizedNames.Where(n => !existingTagNames.Contains(n)).ToList();

        // Create new tags
        if (newTagNames.Count > 0)
        {
            var newTags = newTagNames.Select(name => new Tag { Name = name }).ToList();
            context.Tags.AddRange(newTags);
            await context.SaveChangesAsync();
            existingTags.AddRange(newTags);
        }

        // Create reference tag associations
        var referenceTags = existingTags
            .Where(t => normalizedNames.Contains(t.Name, StringComparer.OrdinalIgnoreCase))
            .Select(tag => new ReferenceTag
            {
                ReferenceItemId = referenceItemId,
                TagId = tag.Id
            })
            .ToList();

        context.ReferenceTags.AddRange(referenceTags);
        await context.SaveChangesAsync();
    }

    private static string? FormatSource(string? externalSource, string? sourcePath)
    {
        if (!string.IsNullOrEmpty(externalSource))
        {
            return externalSource;
        }
        if (!string.IsNullOrEmpty(sourcePath))
        {
            // Extract filename or domain from path/URL
            try
            {
                if (Uri.TryCreate(sourcePath, UriKind.Absolute, out var uri))
                {
                    return uri.Host;
                }
                return Path.GetFileName(sourcePath);
            }
            catch
            {
                return sourcePath;
            }
        }
        return null;
    }
}
