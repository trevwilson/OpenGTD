namespace GTDApp.Features.Reference;

/// <summary>
/// Service for managing Reference items - non-actionable materials stored for future lookup.
/// </summary>
public interface IReferenceService
{
    event Func<Task>? OnChange;

    /// <summary>
    /// Gets all reference items, optionally filtered by tag or search text.
    /// </summary>
    Task<List<ReferenceItemDto>> GetAllAsync(string? tagFilter = null, string? searchText = null);

    /// <summary>
    /// Gets a specific reference item by ID.
    /// </summary>
    Task<ReferenceItemDto?> GetByIdAsync(Guid id);

    /// <summary>
    /// Creates a new reference item.
    /// </summary>
    Task<ReferenceItemDto> CreateAsync(UpdateReferenceItemDto dto);

    /// <summary>
    /// Updates an existing reference item.
    /// </summary>
    Task<ReferenceItemDto> UpdateAsync(Guid id, UpdateReferenceItemDto dto);

    /// <summary>
    /// Deletes a reference item.
    /// </summary>
    Task DeleteAsync(Guid id);

    /// <summary>
    /// Gets all tags with their reference counts.
    /// </summary>
    Task<List<TagDto>> GetAllTagsAsync();
}
