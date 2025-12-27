using FluentValidation;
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

public class ProcessingService : IProcessingService
{
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly IInboxService _inboxService;
    private readonly IValidator<ActionItemDto> _actionValidator;
    private readonly ILogger<ProcessingService> _logger;

    public ProcessingService(
        IDbContextFactory<GTDDbContext> contextFactory,
        IInboxService inboxService,
        IValidator<ActionItemDto> actionValidator,
        ILogger<ProcessingService> logger)
    {
        _contextFactory = contextFactory;
        _inboxService = inboxService;
        _actionValidator = actionValidator;
        _logger = logger;
    }

    public async Task<ProcessingResultDto> ConvertToActionAsync(ConvertToActionDto dto)
    {
        _logger.LogInformation("Converting inbox item {InboxItemId} to action: {Title}", dto.InboxItemId, dto.Title);

        // Validate the action data before proceeding
        var actionDto = new ActionItemDto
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
            Deadline = dto.Deadline
        };

        var validationResult = await _actionValidator.ValidateAsync(actionDto);
        if (!validationResult.IsValid)
        {
            var errors = string.Join("; ", validationResult.Errors.Select(e => e.ErrorMessage));
            _logger.LogWarning("Validation failed for inbox item {InboxItemId}: {Errors}", dto.InboxItemId, errors);
            return new ProcessingResultDto
            {
                Success = false,
                ErrorMessage = $"Validation failed: {errors}",
                ValidationErrors = validationResult.Errors.Select(e => e.ErrorMessage).ToList()
            };
        }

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
            Source = SourceMetadata.From(inboxItem.SourcePath, inboxItem.ExternalId, inboxItem.ExternalSource)
        };

        context.ActionItems.Add(actionItem);

        // Delete the inbox item - source metadata is preserved on the action item
        context.InboxItems.Remove(inboxItem);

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

        var project = new Project
        {
            Title = dto.ProjectTitle,
            Description = dto.ProjectDescription,
            DesiredOutcome = dto.DesiredOutcome,
            Priority = dto.ProjectPriority,
            DueDate = dto.ProjectDueDate,
            Deadline = dto.ProjectDeadline,
            Status = ProjectStatus.Active,
            Source = SourceMetadata.From(inboxItem.SourcePath, inboxItem.ExternalId, inboxItem.ExternalSource)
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

        // Delete the inbox item - source metadata is preserved on the project
        context.InboxItems.Remove(inboxItem);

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

        var somedayItem = new SomedayMaybeItem
        {
            Title = dto.Title,
            Description = dto.Description,
            Category = dto.Category,
            ReviewDate = dto.ReviewDate,
            Source = SourceMetadata.From(inboxItem.SourcePath, inboxItem.ExternalId, inboxItem.ExternalSource)
        };

        context.SomedayMaybeItems.Add(somedayItem);

        // Delete the inbox item - source metadata is preserved on the someday/maybe item
        context.InboxItems.Remove(inboxItem);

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

        var referenceItem = new ReferenceItem
        {
            Title = dto.Title,
            Description = dto.Description,
            FilePath = dto.FilePath ?? inboxItem.SourcePath,
            Source = SourceMetadata.From(inboxItem.SourcePath, inboxItem.ExternalId, inboxItem.ExternalSource)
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

        // Delete the inbox item - source metadata is preserved on the reference item
        context.InboxItems.Remove(inboxItem);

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
        try
        {
            await _inboxService.DeleteAsync(inboxItemId);

            return new ProcessingResultDto
            {
                Success = true,
                Outcome = ProcessingOutcome.Deleted
            };
        }
        catch (Shared.Exceptions.EntityNotFoundException)
        {
            return new ProcessingResultDto
            {
                Success = false,
                ErrorMessage = "Inbox item not found"
            };
        }
    }
}
