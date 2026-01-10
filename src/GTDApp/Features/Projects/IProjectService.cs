namespace GTDApp.Features.Projects;

public interface IProjectService
{
    Task<List<ProjectDto>> GetActiveProjectsAsync();
    Task<List<ProjectDto>> GetAllProjectsAsync(ProjectStatus? status = null);
    Task<ProjectDto?> GetByIdAsync(Guid id);
    Task<ProjectDto> CreateAsync(CreateProjectDto dto);
    Task<ProjectDto> UpdateAsync(Guid id, UpdateProjectDto dto);
    Task CompleteAsync(Guid id);
    Task DeleteAsync(Guid id);
}
