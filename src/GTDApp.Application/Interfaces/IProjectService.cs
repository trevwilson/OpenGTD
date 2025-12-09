using GTDApp.Application.DTOs;
using GTDApp.Domain.Enums;

namespace GTDApp.Application.Interfaces;

public interface IProjectService
{
    Task<List<ProjectDto>> GetActiveProjectsAsync();
    Task<List<ProjectDto>> GetAllProjectsAsync(ProjectStatus? status = null);
    Task<ProjectDto?> GetByIdAsync(int id);
    Task<ProjectDetailDto?> GetDetailByIdAsync(int id);
    Task<ProjectDto> CreateAsync(CreateProjectDto dto);
    Task<ProjectDto> UpdateAsync(int id, UpdateProjectDto dto);
    Task CompleteAsync(int id);
    Task DeleteAsync(int id);
}
