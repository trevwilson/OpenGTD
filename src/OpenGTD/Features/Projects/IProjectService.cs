namespace OpenGTD.Features.Projects;

public interface IProjectService
{
    Task<List<Project>> GetActiveProjectsAsync();
    Task<List<Project>> GetAllProjectsAsync(ProjectStatus? status = null);
    Task<Project?> GetByIdAsync(Guid id);
    Task<Project> CreateAsync(Project input);
    Task<Project> UpdateAsync(Guid id, Project input);
    Task CompleteAsync(Guid id);
    Task DeleteAsync(Guid id);
}
