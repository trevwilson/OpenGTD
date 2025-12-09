using GTDApp.Application.DTOs;
using GTDApp.Application.Interfaces;
using GTDApp.Domain.Entities;
using GTDApp.Domain.Enums;
using GTDApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GTDApp.Infrastructure.Services;

public class ProcessingService : IProcessingService
{
    private readonly GTDDbContext _context;
    private readonly ILogger<ProcessingService> _logger;

    public ProcessingService(GTDDbContext context, ILogger<ProcessingService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ProcessingResultDto> ConvertToActionAsync(ConvertToActionDto dto)
    {
        _logger.LogInformation("Converting inbox item {InboxItemId} to action: {Title}", dto.InboxItemId, dto.Title);

        var inboxItem = await _context.InboxItems.FindAsync(dto.InboxItemId);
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

        _context.ActionItems.Add(actionItem);

        // Mark inbox item as processed
        inboxItem.IsProcessed = true;
        inboxItem.ProcessedAt = DateTime.UtcNow;
        inboxItem.ProcessingOutcome = ProcessingOutcome.ConvertedToAction;
        inboxItem.ResultingActionItemId = actionItem.Id;

        await _context.SaveChangesAsync();

        // Update the resulting ID after save (EF Core sets it)
        inboxItem.ResultingActionItemId = actionItem.Id;
        await _context.SaveChangesAsync();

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
        var inboxItem = await _context.InboxItems.FindAsync(dto.InboxItemId);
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

        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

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

            _context.ActionItems.Add(initialAction);
        }

        // Mark inbox item as processed
        inboxItem.IsProcessed = true;
        inboxItem.ProcessedAt = DateTime.UtcNow;
        inboxItem.ProcessingOutcome = ProcessingOutcome.ConvertedToProject;
        inboxItem.ResultingProjectId = project.Id;

        await _context.SaveChangesAsync();

        return new ProcessingResultDto
        {
            Success = true,
            Outcome = ProcessingOutcome.ConvertedToProject,
            ResultingEntityId = project.Id
        };
    }

    public async Task<ProcessingResultDto> ConvertToSomedayMaybeAsync(ConvertToSomedayMaybeDto dto)
    {
        var inboxItem = await _context.InboxItems.FindAsync(dto.InboxItemId);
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

        _context.SomedayMaybeItems.Add(somedayItem);

        // Mark inbox item as processed
        inboxItem.IsProcessed = true;
        inboxItem.ProcessedAt = DateTime.UtcNow;
        inboxItem.ProcessingOutcome = ProcessingOutcome.SomedayMaybe;

        await _context.SaveChangesAsync();

        return new ProcessingResultDto
        {
            Success = true,
            Outcome = ProcessingOutcome.SomedayMaybe,
            ResultingEntityId = somedayItem.Id
        };
    }

    public async Task<ProcessingResultDto> ConvertToReferenceAsync(ConvertToReferenceDto dto)
    {
        var inboxItem = await _context.InboxItems.FindAsync(dto.InboxItemId);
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

        _context.ReferenceItems.Add(referenceItem);
        await _context.SaveChangesAsync();

        // Add tags if provided
        if (dto.Tags.Any())
        {
            foreach (var tagName in dto.Tags)
            {
                // Find or create tag
                var tag = await _context.Tags.FirstOrDefaultAsync(t => t.Name == tagName);
                if (tag == null)
                {
                    tag = new Tag { Name = tagName };
                    _context.Tags.Add(tag);
                    await _context.SaveChangesAsync();
                }

                _context.ReferenceTags.Add(new ReferenceTag
                {
                    ReferenceItemId = referenceItem.Id,
                    TagId = tag.Id
                });
            }
        }

        // Mark inbox item as processed
        inboxItem.IsProcessed = true;
        inboxItem.ProcessedAt = DateTime.UtcNow;
        inboxItem.ProcessingOutcome = ProcessingOutcome.Reference;

        await _context.SaveChangesAsync();

        return new ProcessingResultDto
        {
            Success = true,
            Outcome = ProcessingOutcome.Reference,
            ResultingEntityId = referenceItem.Id
        };
    }

    public async Task<ProcessingResultDto> DeleteInboxItemAsync(int inboxItemId)
    {
        var inboxItem = await _context.InboxItems.FindAsync(inboxItemId);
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

        await _context.SaveChangesAsync();

        return new ProcessingResultDto
        {
            Success = true,
            Outcome = ProcessingOutcome.Deleted
        };
    }
}
