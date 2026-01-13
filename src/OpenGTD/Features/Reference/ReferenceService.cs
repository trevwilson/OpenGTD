using OpenGTD.Shared.Exceptions;
using OpenGTD.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace OpenGTD.Features.Reference;

public class ReferenceService : IReferenceService
{
    private readonly GTDDbContext _context;
    private readonly ILogger<ReferenceService> _logger;

    public ReferenceService(
        GTDDbContext context,
        ILogger<ReferenceService> logger)
    {
        _context = context;
        _logger = logger;
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1862:Use the 'StringComparison' method overloads to perform case-insensitive string comparisons", Justification = "EFCore query")]
    public async Task<List<ReferenceItem>> GetAllAsync(string? tagFilter = null, string? searchText = null)
    {
        var query = _context.ReferenceItems
            .Include(r => r.ReferenceTags)
                .ThenInclude(rt => rt.Tag)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(tagFilter))
        {
            query = query.Where(r => r.ReferenceTags.Any(rt => rt.Tag.Name == tagFilter));
        }

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var search = searchText.ToLower();
            query = query.Where(r =>
                r.Title.ToLower().Contains(search) ||
                (r.Description != null && r.Description.ToLower().Contains(search)) ||
                r.ReferenceTags.Any(rt => rt.Tag.Name.ToLower().Contains(search)));
        }

        var items = await query
            .OrderByDescending(r => r.ModifiedAt ?? r.CreatedAt)
            .ToListAsync();

        // Populate computed properties
        foreach (var item in items)
        {
            PopulateComputed(item);
        }

        return items;
    }

    public async Task<ReferenceItem?> GetByIdAsync(Guid id)
    {
        var item = await _context.ReferenceItems
            .Include(r => r.ReferenceTags)
                .ThenInclude(rt => rt.Tag)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (item == null)
        {
            return null;
        }

        PopulateComputed(item);
        return item;
    }

    public async Task<ReferenceItem> CreateAsync(ReferenceItem input)
    {
        var item = new ReferenceItem
        {
            Title = input.Title,
            Description = input.Description,
            FilePath = input.FilePath
        };

        _context.ReferenceItems.Add(item);
        await _context.SaveChangesAsync();

        // Handle tags
        await SyncTagsAsync(_context, item.Id, input.Tags);

        _logger.LogInformation("Created reference item with ID {ItemId}", item.Id);

        return (await GetByIdAsync(item.Id))!;
    }

    public async Task<ReferenceItem> UpdateAsync(Guid id, ReferenceItem input)
    {
        var item = await _context.ReferenceItems.FindAsync(id);
        if (item == null)
        {
            throw new EntityNotFoundException("ReferenceItem", id);
        }

        item.Title = input.Title;
        item.Description = input.Description;
        item.FilePath = input.FilePath;

        await _context.SaveChangesAsync();

        // Handle tags
        await SyncTagsAsync(_context, id, input.Tags);

        _logger.LogInformation("Updated reference item with ID {ItemId}", id);

        return (await GetByIdAsync(id))!;
    }

    public async Task DeleteAsync(Guid id)
    {
        var item = await _context.ReferenceItems.FindAsync(id);
        if (item == null)
        {
            throw new EntityNotFoundException("ReferenceItem", id);
        }

        // Delete reference tags first
        var referenceTags = await _context.ReferenceTags
            .Where(rt => rt.ReferenceItemId == id)
            .ToListAsync();
        _context.ReferenceTags.RemoveRange(referenceTags);

        _context.ReferenceItems.Remove(item);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Deleted reference item with ID {ItemId} and title {Title}", id, item.Title);
    }

    public async Task<List<Tag>> GetAllTagsAsync()
    {
        var tags = await _context.Tags
            .Include(t => t.ReferenceTags)
            .OrderBy(t => t.Name)
            .ToListAsync();

        foreach (var tag in tags)
        {
            tag.ReferenceCount = tag.ReferenceTags.Count;
        }

        return tags;
    }

    public async Task<Tag?> GetTagByIdAsync(Guid id)
    {
        var tag = await _context.Tags
            .Include(t => t.ReferenceTags)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (tag != null)
        {
            tag.ReferenceCount = tag.ReferenceTags.Count;
        }

        return tag;
    }

    public async Task<Tag> CreateTagAsync(Tag input)
    {
        var tag = new Tag
        {
            Name = input.Name.Trim(),
            Description = input.Description?.Trim()
        };

        _context.Tags.Add(tag);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Created tag with ID {TagId}", tag.Id);
        return tag;
    }

    public async Task<Tag> UpdateTagAsync(Guid id, Tag input)
    {
        var tag = await _context.Tags.FindAsync(id);
        if (tag == null)
        {
            throw new EntityNotFoundException("Tag", id);
        }

        tag.Name = input.Name.Trim();
        tag.Description = input.Description?.Trim();

        await _context.SaveChangesAsync();

        _logger.LogInformation("Updated tag with ID {TagId}", id);
        return (await GetTagByIdAsync(id))!;
    }

    public async Task DeleteTagAsync(Guid id)
    {
        var tag = await _context.Tags.FindAsync(id);
        if (tag == null)
        {
            throw new EntityNotFoundException("Tag", id);
        }

        // Remove all reference-tag associations first
        var referenceTags = await _context.ReferenceTags
            .Where(rt => rt.TagId == id)
            .ToListAsync();
        _context.ReferenceTags.RemoveRange(referenceTags);

        _context.Tags.Remove(tag);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Deleted tag with ID {TagId}", id);
    }

    public async Task<List<ReferenceTag>> GetAllReferenceTagsAsync()
    {
        return await _context.ReferenceTags.ToListAsync();
    }

    /// <summary>
    /// Populates the computed [NotMapped] properties (Tags, SourceDescription).
    /// </summary>
    private static void PopulateComputed(ReferenceItem item)
    {
        item.Tags = item.ReferenceTags.Select(rt => rt.Tag.Name).OrderBy(n => n).ToList();
        item.SourceDescription = FormatSource(item.Source.ExternalSource, item.Source.SourcePath);
    }

    /// <summary>
    /// Syncs tags for a reference item - creates new tags as needed, removes old associations.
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
