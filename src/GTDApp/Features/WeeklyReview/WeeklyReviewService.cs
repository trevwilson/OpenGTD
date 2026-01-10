using GTDApp.Features.Actions;
using GTDApp.Features.Inbox;
using GTDApp.Features.Projects;
using GTDApp.Features.SomedayMaybe;
using GTDApp.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GTDApp.Features.WeeklyReview;

public class WeeklyReviewService : IWeeklyReviewService
{
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly IInboxService _inboxService;
    private readonly IProjectService _projectService;
    private readonly IActionService _actionService;
    private readonly ISomedayMaybeService _somedayMaybeService;
    private readonly ILogger<WeeklyReviewService> _logger;

    public WeeklyReviewService(
        IDbContextFactory<GTDDbContext> contextFactory,
        IInboxService inboxService,
        IProjectService projectService,
        IActionService actionService,
        ISomedayMaybeService somedayMaybeService,
        ILogger<WeeklyReviewService> logger)
    {
        _contextFactory = contextFactory;
        _inboxService = inboxService;
        _projectService = projectService;
        _actionService = actionService;
        _somedayMaybeService = somedayMaybeService;
        _logger = logger;
    }

    public async Task<WeeklyReviewSummaryDto> GetReviewSummaryAsync()
    {
        _logger.LogInformation("Getting weekly review summary");

        var summary = new WeeklyReviewSummaryDto();

        // Get unprocessed inbox count
        summary.UnprocessedInboxCount = await _inboxService.GetUnprocessedCountAsync();

        // Get projects needing attention
        summary.ProjectsNeedingAttention = await GetProjectsNeedingAttentionAsync();
        summary.ActiveProjectsWithoutNextActions = summary.ProjectsNeedingAttention
            .Count(p => p.Status == ProjectStatus.Active && !p.HasNextAction);

        // Get someday/maybe items due for review
        summary.ItemsDueForReview = await _somedayMaybeService.GetItemsDueForReviewAsync();

        // Get overdue actions
        var actionFilter = new ActionFilterDto
        {
            Status = ActionItemStatus.Active
        };
        var allActiveActions = await _actionService.GetAllActionsAsync(actionFilter);
        var now = DateTime.UtcNow;
        summary.OverdueActions = allActiveActions
            .Where(a => a.Deadline.HasValue && a.Deadline.Value < now)
            .OrderBy(a => a.Deadline)
            .ToList();

        // Get blocked actions
        summary.BlockedActions = allActiveActions
            .Where(a => a.IsBlocked)
            .OrderBy(a => a.ProjectTitle ?? "")
            .ThenBy(a => a.Title)
            .ToList();

        // Get last review date
        await using var context = _contextFactory.CreateDbContext();
        var lastReview = await context.ReviewLogs
            .OrderByDescending(r => r.ReviewDate)
            .FirstOrDefaultAsync();
        summary.LastReviewDate = lastReview?.ReviewDate;

        _logger.LogInformation(
            "Review summary: {InboxCount} inbox items, {ProjectCount} projects need attention, {SomedayCount} someday/maybe items due, {OverdueCount} overdue actions, {BlockedCount} blocked actions",
            summary.UnprocessedInboxCount,
            summary.ProjectsNeedingAttention.Count,
            summary.ItemsDueForReview.Count,
            summary.OverdueActions.Count,
            summary.BlockedActions.Count);

        return summary;
    }

    public async Task<List<ProjectReviewItemDto>> GetProjectsNeedingAttentionAsync()
    {
        var projectsNeedingAttention = new List<ProjectReviewItemDto>();
        var now = DateTime.UtcNow;
        var sevenDaysFromNow = now.AddDays(7);

        // Get active projects
        var activeProjects = await _projectService.GetActiveProjectsAsync();
        foreach (var project in activeProjects)
        {
            // Check if project needs attention
            var needsAttention = false;
            var reviewNote = new List<string>();

            // Check for all tasks completed (project may be done)
            if (project.HasNoIncompleteActions)
            {
                needsAttention = true;
                reviewNote.Add("All tasks completed");
            }
            // Check for all tasks waiting (project is blocked)
            else if (project.HasOnlyWaitingActions)
            {
                needsAttention = true;
                reviewNote.Add("All tasks waiting");
            }
            // Check for missing next actions
            else if (project.HasNoNextActions)
            {
                needsAttention = true;
                reviewNote.Add("No next actions");
            }

            // Check for approaching deadline
            if (project.Deadline.HasValue)
            {
                if (project.Deadline.Value < now)
                {
                    needsAttention = true;
                    reviewNote.Add("Deadline overdue");
                }
                else if (project.Deadline.Value <= sevenDaysFromNow)
                {
                    needsAttention = true;
                    reviewNote.Add("Deadline approaching");
                }
            }

            if (needsAttention)
            {
                var reviewItem = MapToProjectReviewItem(project);
                reviewItem.ReviewNote = string.Join(", ", reviewNote);
                reviewItem.IsApproachingDeadline = project.Deadline.HasValue &&
                    project.Deadline.Value > now &&
                    project.Deadline.Value <= sevenDaysFromNow;
                reviewItem.IsOverdue = project.Deadline.HasValue && project.Deadline.Value < now;
                reviewItem.HasAllTasksCompleted = project.HasNoIncompleteActions;
                reviewItem.HasOnlyWaitingTasks = project.HasOnlyWaitingActions;
                projectsNeedingAttention.Add(reviewItem);
            }
        }

        // Get projects on hold (for potential reactivation review)
        var onHoldProjects = await _projectService.GetAllProjectsAsync(ProjectStatus.OnHold);
        foreach (var project in onHoldProjects)
        {
            var reviewItem = MapToProjectReviewItem(project);
            reviewItem.ReviewNote = "Project on hold - consider reactivating";
            projectsNeedingAttention.Add(reviewItem);
        }

        return projectsNeedingAttention;
    }

    public async Task MarkReviewCompleteAsync()
    {
        _logger.LogInformation("Marking weekly review as complete");

        await using var context = _contextFactory.CreateDbContext();
        var reviewLog = new ReviewLog
        {
            ReviewDate = DateTime.UtcNow
        };

        context.ReviewLogs.Add(reviewLog);
        await context.SaveChangesAsync();

        _logger.LogInformation("Weekly review marked as complete on {ReviewDate}", reviewLog.ReviewDate);
    }

    private static ProjectReviewItemDto MapToProjectReviewItem(ProjectDto project)
    {
        return new ProjectReviewItemDto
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
            ActionItemCount = project.ActionItemCount,
            CompletedActionItemCount = project.CompletedActionItemCount,
            NextActionCount = project.NextActionCount,
            HasNextAction = project.NextActionCount > 0
        };
    }
}
