namespace OpenGTD.Features.Inbox;

/// <summary>
/// Service for managing the GTD inbox (unprocessed items captured for later processing).
/// </summary>
public interface IInboxService
{
    /// <summary>
    /// Gets all unprocessed inbox items.
    /// </summary>
    Task<List<InboxItem>> GetUnprocessedItemsAsync();

    /// <summary>
    /// Gets the next unprocessed item (oldest first) for processing.
    /// </summary>
    /// <returns>The next item to process, or null if inbox is empty.</returns>
    Task<InboxItem?> GetNextUnprocessedItemAsync();

    /// <summary>
    /// Gets an inbox item by ID.
    /// </summary>
    /// <param name="id">The inbox item ID.</param>
    /// <returns>The inbox item, or null if not found.</returns>
    Task<InboxItem?> GetByIdAsync(Guid id);

    /// <summary>
    /// Creates a new inbox item with just title and optional description.
    /// </summary>
    /// <param name="title">The item title.</param>
    /// <param name="description">Optional description.</param>
    /// <returns>The created inbox item.</returns>
    Task<InboxItem> CreateAsync(string title, string? description = null);

    /// <summary>
    /// Creates a new inbox item from a full entity.
    /// </summary>
    /// <param name="input">The inbox item to create.</param>
    /// <returns>The created inbox item with assigned ID.</returns>
    Task<InboxItem> CreateAsync(InboxItem input);

    /// <summary>
    /// Deletes an inbox item (typically after processing).
    /// </summary>
    /// <param name="id">The inbox item ID.</param>
    /// <remarks>Throws EntityNotFoundException if not found.</remarks>
    Task DeleteAsync(Guid id);

    /// <summary>
    /// Gets the count of unprocessed items in the inbox.
    /// </summary>
    Task<int> GetUnprocessedCountAsync();
}
