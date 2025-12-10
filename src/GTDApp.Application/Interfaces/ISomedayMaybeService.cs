using GTDApp.Application.DTOs;

namespace GTDApp.Application.Interfaces;

/// <summary>
/// Service for managing Someday/Maybe items.
/// </summary>
public interface ISomedayMaybeService
{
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
    Task<SomedayMaybeItemDto?> GetByIdAsync(int id);
}

