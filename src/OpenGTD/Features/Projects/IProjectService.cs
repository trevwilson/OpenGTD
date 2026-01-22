namespace OpenGTD.Features.Projects;

/// <summary>
/// Service for managing GTD projects (multi-step outcomes requiring more than one action).
/// </summary>
public interface IProjectService
{
    /// <summary>
    /// Gets all active projects (not completed or abandoned).
    /// </summary>
    Task<List<Project>> GetActiveProjectsAsync();

    /// <summary>
    /// Gets all projects, optionally filtered by status.
    /// </summary>
    /// <param name="status">Optional status filter.</param>
    Task<List<Project>> GetAllProjectsAsync(ProjectStatus? status = null);

    /// <summary>
    /// Gets a project by ID.
    /// </summary>
    /// <param name="id">The project ID.</param>
    /// <returns>The project, or null if not found.</returns>
    Task<Project?> GetByIdAsync(Guid id);

    /// <summary>
    /// Creates a new project.
    /// </summary>
    /// <param name="input">The project to create.</param>
    /// <returns>The created project with assigned ID.</returns>
    Task<Project> CreateAsync(Project input);

    /// <summary>
    /// Updates an existing project.
    /// </summary>
    /// <param name="id">The project ID.</param>
    /// <param name="input">The updated project data.</param>
    /// <returns>The updated project.</returns>
    /// <remarks>Throws EntityNotFoundException if not found.</remarks>
    Task<Project> UpdateAsync(Guid id, Project input);

    /// <summary>
    /// Marks a project as complete.
    /// </summary>
    /// <param name="id">The project ID.</param>
    /// <remarks>Throws EntityNotFoundException if not found.</remarks>
    Task CompleteAsync(Guid id);

    /// <summary>
    /// Deletes a project.
    /// </summary>
    /// <param name="id">The project ID.</param>
    /// <remarks>Throws EntityNotFoundException if not found.</remarks>
    Task DeleteAsync(Guid id);
}
