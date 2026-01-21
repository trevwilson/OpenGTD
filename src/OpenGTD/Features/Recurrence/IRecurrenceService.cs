namespace OpenGTD.Features.Recurrence;

/// <summary>
/// Service for managing recurrence patterns.
/// Instance generation is handled client-side for offline support.
/// </summary>
public interface IRecurrenceService
{
    /// <summary>
    /// Gets all recurrence patterns.
    /// </summary>
    Task<List<RecurrencePattern>> GetAllAsync();

    /// <summary>
    /// Gets a recurrence pattern by ID.
    /// </summary>
    Task<RecurrencePattern?> GetByIdAsync(Guid id);

    /// <summary>
    /// Creates a new recurrence pattern (no instances created server-side).
    /// </summary>
    /// <param name="dto">The recurrence pattern details.</param>
    /// <returns>The created recurrence pattern.</returns>
    Task<RecurrencePattern> CreateAsync(CreateRecurrencePatternDto dto);

    /// <summary>
    /// Creates or updates a recurrence pattern from PowerSync sync.
    /// </summary>
    /// <param name="dto">The synced recurrence pattern data.</param>
    /// <returns>The created or updated recurrence pattern.</returns>
    Task<RecurrencePattern> CreateFromSyncAsync(CreateRecurrencePatternFromSyncDto dto);

    /// <summary>
    /// Updates an existing recurrence pattern.
    /// </summary>
    /// <param name="id">The pattern ID.</param>
    /// <param name="dto">The updated details.</param>
    /// <returns>The updated pattern.</returns>
    Task<RecurrencePattern> UpdateAsync(Guid id, UpdateRecurrencePatternDto dto);

    /// <summary>
    /// Updates a recurrence pattern from PowerSync sync.
    /// </summary>
    /// <param name="id">The pattern ID.</param>
    /// <param name="dto">The synced recurrence pattern data.</param>
    Task UpdateFromSyncAsync(Guid id, UpdateRecurrencePatternFromSyncDto dto);

    /// <summary>
    /// Deactivates a recurrence pattern, stopping future occurrences.
    /// </summary>
    /// <param name="id">The pattern ID.</param>
    Task DeactivateAsync(Guid id);

    /// <summary>
    /// Reactivates a previously deactivated pattern.
    /// </summary>
    /// <param name="id">The pattern ID.</param>
    Task ReactivateAsync(Guid id);

    /// <summary>
    /// Deletes a recurrence pattern.
    /// </summary>
    /// <param name="id">The pattern ID.</param>
    Task DeleteAsync(Guid id);

    // Recurrence instance generation is client-owned for offline support.
}
