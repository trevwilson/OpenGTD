namespace OpenGTD.Features.Contexts;

/// <summary>
/// Service for managing GTD contexts (locations or resources needed for actions).
/// </summary>
public interface IContextService
{
    /// <summary>
    /// Gets all active (non-archived) contexts.
    /// </summary>
    Task<List<Context>> GetActiveContextsAsync();

    /// <summary>
    /// Gets all contexts including archived ones.
    /// </summary>
    Task<List<Context>> GetAllAsync();

    /// <summary>
    /// Gets a context by ID.
    /// </summary>
    /// <param name="id">The context ID.</param>
    /// <returns>The context, or null if not found.</returns>
    Task<Context?> GetByIdAsync(Guid id);

    /// <summary>
    /// Creates a new context.
    /// </summary>
    /// <param name="input">The context to create.</param>
    /// <returns>The created context with assigned ID.</returns>
    Task<Context> CreateAsync(Context input);

    /// <summary>
    /// Updates an existing context.
    /// </summary>
    /// <param name="id">The context ID.</param>
    /// <param name="input">The updated context data.</param>
    /// <returns>The updated context.</returns>
    /// <remarks>Throws EntityNotFoundException if not found.</remarks>
    Task<Context> UpdateAsync(Guid id, Context input);

    /// <summary>
    /// Deletes a context.
    /// </summary>
    /// <param name="id">The context ID.</param>
    /// <remarks>Throws EntityNotFoundException if not found.</remarks>
    Task DeleteAsync(Guid id);
}
