using GTDApp.Features.Actions;
using GTDApp.Features.Inbox;
using GTDApp.Features.Projects;
using GTDApp.Features.Reference;
using GTDApp.Features.SomedayMaybe;
using GTDApp.Shared;
using GTDApp.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GTDApp.Features.Processing;

// TODO: Improve inbox item conversion to preserve important data across all entity types:
// - SourcePath (URL or file path where the item originated)
// - ExternalId/ExternalSource (for integration traceability)
// - CapturedAt (original capture timestamp vs entity CreatedAt)
// Currently ActionItem has SourceInboxItemId FK but Project/SomedayMaybe/Reference don't.
// Consider adding these fields directly to all entity types and copying at conversion time
// rather than maintaining FK references to InboxItem (which may be cleaned up later).

public class ProcessingService : IProcessingService
{
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly ILogger<ProcessingService> _logger;

    public ProcessingService(IDbContextFactory<GTDDbContext> contextFactory, ILogger<ProcessingService> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    public async Task<ProcessingResultDto> ConvertToActionAsync(ConvertToActionDto dto)
    {
        _logger.LogInformation("Converting inbox item {InboxItemId} to action: {Title}", dto.InboxItemId, dto.Title);

        using var context = _contextFactory.CreateDbContext();
        var inboxItem = await context.InboxItems.FindAsync(dto.InboxItemId);
        if (inboxItem == null)
        {
            _logger.LogWarning("Attempted to convert non-existent inbox item with ID: {InboxItemId}", dto.InboxItemId);
            return new ProcessingResultDto
            {
                Success = false,
                ErrorMessage = "Inbox item not found"
            };
        }

        if (inboxItem.IsProcessed)
        {
            _logger.LogWarning("Attempted to convert already processed inbox item with ID: {InboxItemId}", dto.InboxItemId);
            return new ProcessingResultDto
            {
                Success = false,
                ErrorMessage = "Inbox item has already been processed"
            };
        }

        var actionItem = new ActionItem
        {
            Title = dto.Title,
            Description = dto.Description,
            ContextId = dto.ContextId,
            ProjectId = dto.ProjectId,
            IsNextAction = dto.IsNextAction,
            Priority = dto.Priority,
            EnergyLevel = dto.EnergyLevel,
            EstimatedMinutes = dto.EstimatedMinutes,
            StartDate = dto.StartDate,
            DueDate = dto.DueDate,
            Deadline = dto.Deadline,
            Status = ActionItemStatus.Active,
            SourceInboxItemId = dto.InboxItemId
        };

        context.ActionItems.Add(actionItem);

        // Mark inbox item as processed
        inboxItem.IsProcessed = true;
        inboxItem.ProcessedAt = DateTime.UtcNow;
        inboxItem.ProcessingOutcome = ProcessingOutcome.ConvertedToAction;

        await context.SaveChangesAsync();

        _logger.LogInformation("Successfully converted inbox item {InboxItemId} to action item {ActionItemId}",
            dto.InboxItemId, actionItem.Id);

        return new ProcessingResultDto
        {
            Success = true,
            Outcome = ProcessingOutcome.ConvertedToAction,
            ResultingEntityId = actionItem.Id
        };
    }

    public async Task<ProcessingResultDto> ConvertToProjectAsync(ConvertToProjectDto dto)
    {
        using var context = _contextFactory.CreateDbContext();
        var inboxItem = await context.InboxItems.FindAsync(dto.InboxItemId);
        if (inboxItem == null)
        {
            return new ProcessingResultDto
            {
                Success = false,
                ErrorMessage = "Inbox item not found"
            };
        }

        if (inboxItem.IsProcessed)
        {
            return new ProcessingResultDto
            {
                Success = false,
                ErrorMessage = "Inbox item has already been processed"
            };
        }

        var project = new Project
        {
            Title = dto.ProjectTitle,
            Description = dto.ProjectDescription,
            DesiredOutcome = dto.DesiredOutcome,
            Priority = dto.ProjectPriority,
            DueDate = dto.ProjectDueDate,
            Deadline = dto.ProjectDeadline,
            Status = ProjectStatus.Active
        };

        context.Projects.Add(project);
        await context.SaveChangesAsync();

        // Create initial next action if provided (GTD best practice)
        if (!string.IsNullOrWhiteSpace(dto.InitialActionTitle))
        {
            var initialAction = new ActionItem
            {
                Title = dto.InitialActionTitle,
                ProjectId = project.Id,
                ContextId = dto.InitialActionContextId,
                EnergyLevel = dto.InitialActionEnergyLevel,
                EstimatedMinutes = dto.InitialActionEstimatedMinutes,
                IsNextAction = true,
                Status = ActionItemStatus.Active,
                Priority = dto.ProjectPriority
            };

            context.ActionItems.Add(initialAction);
        }

        // Mark inbox item as processed
        inboxItem.IsProcessed = true;
        inboxItem.ProcessedAt = DateTime.UtcNow;
        inboxItem.ProcessingOutcome = ProcessingOutcome.ConvertedToProject;

        await context.SaveChangesAsync();

        return new ProcessingResultDto
        {
            Success = true,
            Outcome = ProcessingOutcome.ConvertedToProject,
            ResultingEntityId = project.Id
        };
    }

    public async Task<ProcessingResultDto> ConvertToSomedayMaybeAsync(ConvertToSomedayMaybeDto dto)
    {
        using var context = _contextFactory.CreateDbContext();
        var inboxItem = await context.InboxItems.FindAsync(dto.InboxItemId);
        if (inboxItem == null)
        {
            return new ProcessingResultDto
            {
                Success = false,
                ErrorMessage = "Inbox item not found"
            };
        }

        if (inboxItem.IsProcessed)
        {
            return new ProcessingResultDto
            {
                Success = false,
                ErrorMessage = "Inbox item has already been processed"
            };
        }

        var somedayItem = new SomedayMaybeItem
        {
            Title = dto.Title,
            Description = dto.Description,
            Category = dto.Category,
            ReviewDate = dto.ReviewDate,
            SourceInboxItemId = dto.InboxItemId
        };

        context.SomedayMaybeItems.Add(somedayItem);

        // Mark inbox item as processed
        inboxItem.IsProcessed = true;
        inboxItem.ProcessedAt = DateTime.UtcNow;
        inboxItem.ProcessingOutcome = ProcessingOutcome.SomedayMaybe;

        await context.SaveChangesAsync();

        return new ProcessingResultDto
        {
            Success = true,
            Outcome = ProcessingOutcome.SomedayMaybe,
            ResultingEntityId = somedayItem.Id
        };
    }

    public async Task<ProcessingResultDto> ConvertToReferenceAsync(ConvertToReferenceDto dto)
    {
        using var context = _contextFactory.CreateDbContext();
        var inboxItem = await context.InboxItems.FindAsync(dto.InboxItemId);
        if (inboxItem == null)
        {
            return new ProcessingResultDto
            {
                Success = false,
                ErrorMessage = "Inbox item not found"
            };
        }

        if (inboxItem.IsProcessed)
        {
            return new ProcessingResultDto
            {
                Success = false,
                ErrorMessage = "Inbox item has already been processed"
            };
        }

        var referenceItem = new ReferenceItem
        {
            Title = dto.Title,
            Description = dto.Description,
            FilePath = dto.FilePath ?? inboxItem.SourcePath,
            SourceInboxItemId = dto.InboxItemId
        };

        context.ReferenceItems.Add(referenceItem);
        await context.SaveChangesAsync();

        // Add tags if provided - batch creation for better performance
        if (dto.Tags.Any())
        {
            // Get existing tags in one query
            var existingTags = await context.Tags
                .Where(t => dto.Tags.Contains(t.Name))
                .ToListAsync();

            var existingTagNames = existingTags.Select(t => t.Name).ToHashSet();
            var newTagNames = dto.Tags.Except(existingTagNames).ToList();

            // Create all new tags at once
            if (newTagNames.Any())
            {
                var newTags = newTagNames.Select(name => new Tag { Name = name }).ToList();
                context.Tags.AddRange(newTags);
                await context.SaveChangesAsync();

                // Add new tags to existing tags list
                existingTags.AddRange(newTags);
            }

            // Create all reference tag relationships at once
            var referenceTags = existingTags
                .Where(t => dto.Tags.Contains(t.Name))
                .Select(tag => new ReferenceTag
                {
                    ReferenceItemId = referenceItem.Id,
                    TagId = tag.Id
                })
                .ToList();

            context.ReferenceTags.AddRange(referenceTags);
        }

        // Mark inbox item as processed
        inboxItem.IsProcessed = true;
        inboxItem.ProcessedAt = DateTime.UtcNow;
        inboxItem.ProcessingOutcome = ProcessingOutcome.Reference;

        await context.SaveChangesAsync();

        return new ProcessingResultDto
        {
            Success = true,
            Outcome = ProcessingOutcome.Reference,
            ResultingEntityId = referenceItem.Id
        };
    }

    public async Task<ProcessingResultDto> DeleteInboxItemAsync(int inboxItemId)
    {
        using var context = _contextFactory.CreateDbContext();
        var inboxItem = await context.InboxItems.FindAsync(inboxItemId);
        if (inboxItem == null)
        {
            return new ProcessingResultDto
            {
                Success = false,
                ErrorMessage = "Inbox item not found"
            };
        }

        if (inboxItem.IsProcessed)
        {
            return new ProcessingResultDto
            {
                Success = false,
                ErrorMessage = "Inbox item has already been processed"
            };
        }

        // Mark as processed with Deleted outcome (keeps history)
        inboxItem.IsProcessed = true;
        inboxItem.ProcessedAt = DateTime.UtcNow;
        inboxItem.ProcessingOutcome = ProcessingOutcome.Deleted;

        await context.SaveChangesAsync();

        return new ProcessingResultDto
        {
            Success = true,
            Outcome = ProcessingOutcome.Deleted
        };
    }
}
