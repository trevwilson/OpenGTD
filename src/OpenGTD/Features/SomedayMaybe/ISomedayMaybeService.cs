using OpenGTD.Features.Actions;

namespace OpenGTD.Features.SomedayMaybe;

/// <summary>
/// Service for managing Someday/Maybe items.
/// </summary>
public interface ISomedayMaybeService
{
    /// <summary>
    /// Gets all someday/maybe items, optionally filtered by category.
    /// </summary>
    Task<List<SomedayMaybeItem>> GetAllAsync(string? category = null);

    /// <summary>
    /// Gets all unique categories from someday/maybe items.
    /// </summary>
    Task<List<string>> GetCategoriesAsync();

    /// <summary>
    /// Gets items that are due for review (ReviewDate is today or earlier).
    /// </summary>
    Task<List<SomedayMaybeItem>> GetItemsDueForReviewAsync();

    /// <summary>
    /// Gets a specific someday/maybe item by ID.
    /// </summary>
    Task<SomedayMaybeItem?> GetByIdAsync(Guid id);

    /// <summary>
    /// Creates a new someday/maybe item.
    /// </summary>
    Task<SomedayMaybeItem> CreateAsync(SomedayMaybeItem input);

    /// <summary>
    /// Updates an existing someday/maybe item.
    /// </summary>
    Task<SomedayMaybeItem> UpdateAsync(Guid id, SomedayMaybeItem input);

    /// <summary>
    /// Deletes a someday/maybe item.
    /// </summary>
    Task DeleteAsync(Guid id);

    /// <summary>
    /// Converts a someday/maybe item to an action item and deletes the original item.
    /// </summary>
    Task<ActionItem> ConvertToActionAsync(Guid id, ConvertSomedayMaybeToActionDto dto);
}
