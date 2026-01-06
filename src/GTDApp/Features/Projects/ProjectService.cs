using GTDApp.Features.Actions;
using GTDApp.Shared.Exceptions;
using GTDApp.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GTDApp.Features.Projects;

public class ProjectService : IProjectService
{
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly ILogger<ProjectService> _logger;

    public event Func<Task>? OnChange;

    public ProjectService(IDbContextFactory<GTDDbContext> contextFactory, ILogger<ProjectService> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    private async Task NotifyChangeAsync()
    {
        if (OnChange != null)
        {
            await OnChange.Invoke();
        }
    }

    public async Task<List<ProjectDto>> GetActiveProjectsAsync()
    {
        return await GetAllProjectsAsync(ProjectStatus.Active);
    }

    public async Task<List<ProjectDto>> GetAllProjectsAsync(ProjectStatus? status = null)
    {
        _logger.LogInformation("Getting all projects with status filter: {Status}", status);

        using var context = _contextFactory.CreateDbContext();
        var query = context.Projects
            .Include(p => p.ActionItems)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(p => p.Status == status.Value);
        }

        var projects = await query
            .OrderBy(p => p.Status)
            .ThenByDescending(p => p.Priority)
            .ThenBy(p => p.CreatedAt)
            .ToListAsync();

        var result = projects.Select(p => MapToDto(p)).ToList();

        _logger.LogInformation("Found {Count} projects", result.Count);
        return result;
    }

    public async Task<ProjectDto?> GetByIdAsync(int id)
    {
        using var context = _contextFactory.CreateDbContext();
        var project = await context.Projects
            .Include(p => p.ActionItems)
            .FirstOrDefaultAsync(p => p.Id == id);

        return project == null ? null : MapToDto(project);
    }

    public async Task<ProjectDetailDto?> GetDetailByIdAsync(int id)
    {
        using var context = _contextFactory.CreateDbContext();
        var project = await context.Projects
            .Include(p => p.ActionItems)
                .ThenInclude(a => a.Context)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project == null)
        {
            return null;
        }

        return new ProjectDetailDto
        {
            Id = project.Id,
            Title = project.Title,
            Description = project.Description,
            DesiredOutcome = project.DesiredOutcome,
            Status = project.Status,
            Priority = project.Priority,
            StartDate = project.StartDate,
            DueDate = project.DueDate,
            Deadline = project.Deadline,
            CompletedAt = project.CompletedAt,
            CreatedAt = project.CreatedAt,
            ActionItems = project.ActionItems
                .Select(a => new ActionItemDto
                {
                    Id = a.Id,
                    Title = a.Title,
                    Description = a.Description,
                    ContextId = a.ContextId,
                    ContextName = a.Context?.Name,
                    ProjectId = a.ProjectId,
                    Status = a.Status,
                    Priority = a.Priority,
                    EnergyLevel = a.EnergyLevel,
                    EstimatedMinutes = a.EstimatedMinutes,
                    StartDate = a.StartDate,
                    DueDate = a.DueDate,
                    Deadline = a.Deadline,
                    IsNextAction = a.IsNextAction,
                    CreatedAt = a.CreatedAt,
                    CompletedAt = a.CompletedAt
                })
                .OrderBy(a => a.Status)
                .ThenByDescending(a => a.IsNextAction)
                .ThenBy(a => a.CreatedAt)
                .ToList(),
            NextActions = project.ActionItems
                .Where(a => a.IsNextAction && a.Status == ActionItemStatus.Active)
                .Select(a => new ActionItemDto
                {
                    Id = a.Id,
                    Title = a.Title,
                    Description = a.Description,
                    ContextId = a.ContextId,
                    ContextName = a.Context?.Name,
                    ProjectId = a.ProjectId,
                    Status = a.Status,
                    Priority = a.Priority,
                    EnergyLevel = a.EnergyLevel,
                    EstimatedMinutes = a.EstimatedMinutes,
                    StartDate = a.StartDate,
                    DueDate = a.DueDate,
                    Deadline = a.Deadline,
                    IsNextAction = a.IsNextAction,
                    CreatedAt = a.CreatedAt,
                    CompletedAt = a.CompletedAt
                })
                .ToList()
        };
    }

    public async Task<ProjectDto> CreateAsync(CreateProjectDto dto)
    {
        _logger.LogInformation("Creating new project: {Title}", dto.Title);

        using var context = _contextFactory.CreateDbContext();
        var project = new Project
        {
            Title = dto.Title,
            Description = dto.Description,
            DesiredOutcome = dto.DesiredOutcome,
            Priority = dto.Priority,
            StartDate = dto.StartDate,
            DueDate = dto.DueDate,
            Deadline = dto.Deadline,
            Status = ProjectStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        context.Projects.Add(project);
        await context.SaveChangesAsync();

        // Create initial action if provided
        if (!string.IsNullOrWhiteSpace(dto.InitialActionTitle))
        {
            var initialAction = new ActionItem
            {
                Title = dto.InitialActionTitle,
                ProjectId = project.Id,
                IsNextAction = true,
                Status = ActionItemStatus.Active,
                Priority = dto.Priority,
                CreatedAt = DateTime.UtcNow
            };

            context.ActionItems.Add(initialAction);
            await context.SaveChangesAsync();

            _logger.LogInformation("Created initial action '{ActionTitle}' for project {ProjectId}",
                dto.InitialActionTitle, project.Id);
        }

        _logger.LogInformation("Project {ProjectId} created successfully", project.Id);

        // Reload with action items for the DTO
        project = await context.Projects
            .Include(p => p.ActionItems)
            .FirstAsync(p => p.Id == project.Id);

        await NotifyChangeAsync();
        return MapToDto(project);
    }

    public async Task<ProjectDto> UpdateAsync(int id, UpdateProjectDto dto)
    {
        _logger.LogInformation("Updating project {Id}", id);

        using var context = _contextFactory.CreateDbContext();
        var project = await context.Projects
            .Include(p => p.ActionItems)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project == null)
        {
            throw new EntityNotFoundException("Project", id);
        }

        project.Title = dto.Title;
        project.Description = dto.Description;
        project.DesiredOutcome = dto.DesiredOutcome;
        project.Status = dto.Status;
        project.Priority = dto.Priority;
        project.StartDate = dto.StartDate;
        project.DueDate = dto.DueDate;
        project.Deadline = dto.Deadline;

        await context.SaveChangesAsync();

        _logger.LogInformation("Project {Id} updated successfully", id);
        await NotifyChangeAsync();
        return MapToDto(project);
    }

    public async Task CompleteAsync(int id)
    {
        _logger.LogInformation("Completing project {Id}", id);

        using var context = _contextFactory.CreateDbContext();
        var project = await context.Projects.FindAsync(id);
        if (project == null)
        {
            _logger.LogWarning("Attempted to complete non-existent project {Id}", id);
            throw new EntityNotFoundException("Project", id);
        }

        project.Status = ProjectStatus.Completed;
        project.CompletedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();

        _logger.LogInformation("Project {Id} marked as completed", id);
        await NotifyChangeAsync();
    }

    public async Task DeleteAsync(int id)
    {
        _logger.LogInformation("Deleting project {Id}", id);

        using var context = _contextFactory.CreateDbContext();
        var project = await context.Projects.FindAsync(id);
        if (project == null)
        {
            _logger.LogWarning("Attempted to delete non-existent project {Id}", id);
            throw new EntityNotFoundException("Project", id);
        }

        context.Projects.Remove(project);
        await context.SaveChangesAsync();

        _logger.LogInformation("Project {Id} deleted successfully", id);
        await NotifyChangeAsync();
    }

    private static ProjectDto MapToDto(Project project)
    {
        return new ProjectDto
        {
            Id = project.Id,
            Title = project.Title,
            Description = project.Description,
            DesiredOutcome = project.DesiredOutcome,
            Status = project.Status,
            Priority = project.Priority,
            StartDate = project.StartDate,
            DueDate = project.DueDate,
            Deadline = project.Deadline,
            CompletedAt = project.CompletedAt,
            CreatedAt = project.CreatedAt,
            ActionItemCount = project.ActionItems.Count,
            CompletedActionItemCount = project.ActionItems.Count(a => a.Status == ActionItemStatus.Completed),
            NextActionCount = project.ActionItems.Count(a => a.IsNextAction && a.Status == ActionItemStatus.Active),
            ActiveActionCount = project.ActionItems.Count(a => a.Status == ActionItemStatus.Active),
            WaitingActionCount = project.ActionItems.Count(a => a.Status == ActionItemStatus.Waiting)
        };
    }
}
