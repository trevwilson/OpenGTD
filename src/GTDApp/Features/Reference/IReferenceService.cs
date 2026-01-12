namespace GTDApp.Features.Reference;

/// <summary>
/// Service for managing Reference items - non-actionable materials stored for future lookup.
/// </summary>
public interface IReferenceService
{
    /// <summary>
    /// Gets all reference items, optionally filtered by tag or search text.
    /// </summary>
    Task<List<ReferenceItem>> GetAllAsync(string? tagFilter = null, string? searchText = null);

    /// <summary>
    /// Gets a specific reference item by ID.
    /// </summary>
    Task<ReferenceItem?> GetByIdAsync(Guid id);

    /// <summary>
    /// Creates a new reference item.
    /// </summary>
    Task<ReferenceItem> CreateAsync(ReferenceItem input);

    /// <summary>
    /// Updates an existing reference item.
    /// </summary>
    Task<ReferenceItem> UpdateAsync(Guid id, ReferenceItem input);

    /// <summary>
    /// Deletes a reference item.
    /// </summary>
    Task DeleteAsync(Guid id);

    /// <summary>
    /// Gets all tags with their reference counts.
    /// </summary>
    Task<List<TagDto>> GetAllTagsAsync();
}
