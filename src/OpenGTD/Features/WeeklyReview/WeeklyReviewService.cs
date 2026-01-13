using OpenGTD.Features.Actions;
using OpenGTD.Features.Inbox;
using OpenGTD.Features.Projects;
using OpenGTD.Features.SomedayMaybe;
using OpenGTD.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace OpenGTD.Features.WeeklyReview;

public class WeeklyReviewService : IWeeklyReviewService
{
    private readonly GTDDbContext _context;
    private readonly IInboxService _inboxService;
    private readonly IProjectService _projectService;
    private readonly IActionService _actionService;
    private readonly ISomedayMaybeService _somedayMaybeService;
    private readonly ILogger<WeeklyReviewService> _logger;

    public WeeklyReviewService(
        GTDDbContext context,
        IInboxService inboxService,
        IProjectService projectService,
        IActionService actionService,
        ISomedayMaybeService somedayMaybeService,
        ILogger<WeeklyReviewService> logger)
    {
        _context = context;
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

        // Get overdue and blocked actions via service
        var actionFilter = new ActionFilterDto { Status = ActionItemStatus.Active };
        var allActiveActions = await _actionService.GetAllActionsAsync(actionFilter);
        var now = DateTime.UtcNow;

        summary.OverdueActions = allActiveActions
            .Where(a => a.Deadline.HasValue && a.Deadline.Value < now)
            .OrderBy(a => a.Deadline)
            .ToList();

        summary.BlockedActions = allActiveActions
            .Where(a => a.IsBlocked)
            .OrderBy(a => a.Title)
            .ToList();

        // Get last review date (still direct DB - no service for ReviewLogs)
        var lastReview = await _context.ReviewLogs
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

        // Get active projects via service (includes ActionItems with computed properties)
        var activeProjects = await _projectService.GetActiveProjectsAsync();

        foreach (var project in activeProjects)
        {
            // Use computed properties from the entity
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
                projectsNeedingAttention.Add(new ProjectReviewItemDto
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
                    HasNextAction = project.NextActionCount > 0,
                    ReviewNote = string.Join(", ", reviewNote),
                    IsApproachingDeadline = project.Deadline.HasValue &&
                        project.Deadline.Value > now &&
                        project.Deadline.Value <= sevenDaysFromNow,
                    IsOverdue = project.Deadline.HasValue && project.Deadline.Value < now,
                    HasAllTasksCompleted = project.HasNoIncompleteActions,
                    HasOnlyWaitingTasks = project.HasOnlyWaitingActions
                });
            }
        }

        // Get projects on hold (for potential reactivation review)
        var onHoldProjects = await _projectService.GetAllProjectsAsync(ProjectStatus.OnHold);

        foreach (var project in onHoldProjects)
        {
            projectsNeedingAttention.Add(new ProjectReviewItemDto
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
                HasNextAction = project.NextActionCount > 0,
                ReviewNote = "Project on hold - consider reactivating"
            });
        }

        return projectsNeedingAttention;
    }

    public async Task MarkReviewCompleteAsync()
    {
        _logger.LogInformation("Marking weekly review as complete");

        var reviewLog = new ReviewLog
        {
            ReviewDate = DateTime.UtcNow
        };

        _context.ReviewLogs.Add(reviewLog);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Weekly review marked as complete on {ReviewDate}", reviewLog.ReviewDate);
    }
}
