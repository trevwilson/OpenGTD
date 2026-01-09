using GTDApp.Features.Actions;

namespace GTDApp.Features.SomedayMaybe;

/// <summary>
/// Service for managing Someday/Maybe items.
/// </summary>
public interface ISomedayMaybeService
{
    event Func<Task>? OnChange;
    /// <summary>
    /// Gets all someday/maybe items, optionally filtered by category.
    /// </summary>
    Task<List<SomedayMaybeItemDto>> GetAllAsync(string? category = null);

    /// <summary>
    /// Gets all unique categories from someday/maybe items.
    /// </summary>
    Task<List<string>> GetCategoriesAsync();

    /// <summary>
    /// Gets items that are due for review (ReviewDate <= today).
    /// </summary>
    Task<List<SomedayMaybeItemDto>> GetItemsDueForReviewAsync();

    /// <summary>
    /// Gets a specific someday/maybe item by ID.
    /// </summary>
    Task<SomedayMaybeItemDto?> GetByIdAsync(Guid id);

    /// <summary>
    /// Creates a new someday/maybe item.
    /// </summary>
    Task<SomedayMaybeItemDto> CreateAsync(UpdateSomedayMaybeDto dto);

    /// <summary>
    /// Updates an existing someday/maybe item.
    /// </summary>
    Task<SomedayMaybeItemDto> UpdateAsync(Guid id, UpdateSomedayMaybeDto dto);

    /// <summary>
    /// Deletes a someday/maybe item.
    /// </summary>
    Task DeleteAsync(Guid id);

    /// <summary>
    /// Converts a someday/maybe item to an action item and deletes the original item.
    /// </summary>
    Task<ActionItemDto> ConvertToActionAsync(Guid id, ConvertSomedayMaybeToActionDto dto);
}
