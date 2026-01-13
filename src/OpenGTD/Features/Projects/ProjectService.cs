using OpenGTD.Features.Actions;
using OpenGTD.Shared.Exceptions;
using OpenGTD.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace OpenGTD.Features.Projects;

public class ProjectService : IProjectService
{
    private readonly GTDDbContext _context;
    private readonly ILogger<ProjectService> _logger;

    public ProjectService(GTDDbContext context, ILogger<ProjectService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<Project>> GetActiveProjectsAsync()
    {
        return await GetAllProjectsAsync(ProjectStatus.Active);
    }

    public async Task<List<Project>> GetAllProjectsAsync(ProjectStatus? status = null)
    {
        _logger.LogInformation("Getting all projects with status filter: {Status}", status);

        var query = _context.Projects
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

        _logger.LogInformation("Found {Count} projects", projects.Count);
        return projects;
    }

    public async Task<Project?> GetByIdAsync(Guid id)
    {
        return await _context.Projects
            .Include(p => p.ActionItems)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<Project> CreateAsync(Project input)
    {
        _logger.LogInformation("Creating new project: {Title}", input.Title);

        var project = new Project
        {
            Title = input.Title,
            Description = input.Description,
            DesiredOutcome = input.DesiredOutcome,
            Priority = input.Priority,
            StartDate = input.StartDate,
            DueDate = input.DueDate,
            Deadline = input.Deadline,
            Status = ProjectStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        // Create initial action if provided
        if (!string.IsNullOrWhiteSpace(input.InitialActionTitle))
        {
            var initialAction = new ActionItem
            {
                Title = input.InitialActionTitle,
                ProjectId = project.Id,
                IsNextAction = true,
                Status = ActionItemStatus.Active,
                Priority = input.Priority,
                CreatedAt = DateTime.UtcNow
            };

            _context.ActionItems.Add(initialAction);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Created initial action '{ActionTitle}' for project {ProjectId}",
                input.InitialActionTitle, project.Id);
        }

        _logger.LogInformation("Project {ProjectId} created successfully", project.Id);

        // Reload with action items for computed properties
        return await _context.Projects
            .Include(p => p.ActionItems)
            .FirstAsync(p => p.Id == project.Id);
    }

    public async Task<Project> UpdateAsync(Guid id, Project input)
    {
        _logger.LogInformation("Updating project {Id}", id);

        var project = await _context.Projects
            .Include(p => p.ActionItems)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project == null)
        {
            throw new EntityNotFoundException("Project", id);
        }

        project.Title = input.Title;
        project.Description = input.Description;
        project.DesiredOutcome = input.DesiredOutcome;
        project.Status = input.Status;
        project.Priority = input.Priority;
        project.StartDate = input.StartDate;
        project.DueDate = input.DueDate;
        project.Deadline = input.Deadline;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Project {Id} updated successfully", id);
        return project;
    }

    public async Task CompleteAsync(Guid id)
    {
        _logger.LogInformation("Completing project {Id}", id);

        var project = await _context.Projects.FindAsync(id);
        if (project == null)
        {
            _logger.LogWarning("Attempted to complete non-existent project {Id}", id);
            throw new EntityNotFoundException("Project", id);
        }

        project.Status = ProjectStatus.Completed;
        project.CompletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Project {Id} marked as completed", id);
    }

    public async Task DeleteAsync(Guid id)
    {
        _logger.LogInformation("Deleting project {Id}", id);

        var project = await _context.Projects.FindAsync(id);
        if (project == null)
        {
            _logger.LogWarning("Attempted to delete non-existent project {Id}", id);
            throw new EntityNotFoundException("Project", id);
        }

        _context.Projects.Remove(project);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Project {Id} deleted successfully", id);
    }
}
