using FluentValidation;
using GTDApp.Features.Actions;
using GTDApp.Features.Inbox;
using GTDApp.Features.Projects;
using GTDApp.Features.Reference;
using GTDApp.Features.SomedayMaybe;
using GTDApp.Shared;
using GTDApp.Shared.Persistence;
using GTDApp.Shared.Validation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace GTDApp.Features.Processing;

public class ProcessingService : IProcessingService
{
    private readonly GTDDbContext _context;
    private readonly IInboxService _inboxService;
    private readonly IValidator<ActionItemDto> _actionValidator;
    private readonly ILogger<ProcessingService> _logger;

    public ProcessingService(
        GTDDbContext context,
        IInboxService inboxService,
        IValidator<ActionItemDto> actionValidator,
        ILogger<ProcessingService> logger)
    {
        _context = context;
        _inboxService = inboxService;
        _actionValidator = actionValidator;
        _logger = logger;
    }

    /// <summary>
    /// Begins a transaction only if not already in one.
    /// Returns a TransactionScope that handles commit/rollback appropriately.
    /// This allows the service to work both standalone and within an ambient transaction (e.g., tests).
    /// </summary>
    private static async Task<TransactionScope> BeginTransactionIfNeededAsync(GTDDbContext context)
    {
        var existingTransaction = context.Database.CurrentTransaction;
        if (existingTransaction != null)
        {
            // Already in a transaction - return a no-op scope
            return new TransactionScope(null, ownsTransaction: false);
        }

        var transaction = await context.Database.BeginTransactionAsync();
        return new TransactionScope(transaction, ownsTransaction: true);
    }

    /// <summary>
    /// Manages transaction lifecycle, only committing/disposing if we own the transaction.
    /// </summary>
    private readonly struct TransactionScope : IAsyncDisposable
    {
        private readonly IDbContextTransaction? _transaction;
        private readonly bool _ownsTransaction;

        public TransactionScope(IDbContextTransaction? transaction, bool ownsTransaction)
        {
            _transaction = transaction;
            _ownsTransaction = ownsTransaction;
        }

        public async Task CommitAsync()
        {
            if (_ownsTransaction && _transaction != null)
            {
                await _transaction.CommitAsync();
            }
        }

        public async Task RollbackAsync()
        {
            if (_ownsTransaction && _transaction != null)
            {
                await _transaction.RollbackAsync();
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_ownsTransaction && _transaction != null)
            {
                await _transaction.DisposeAsync();
            }
        }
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
            var fieldErrors = ValidationErrorHelper.ToFieldErrors(validationResult.Errors);
            var allErrors = string.Join("; ", validationResult.Errors.Select(e => e.ErrorMessage));
            _logger.LogWarning("Validation failed for inbox item {InboxItemId}: {Errors}", dto.InboxItemId, allErrors);
            return new ProcessingResultDto
            {
                Success = false,
                ErrorMessage = $"Validation failed: {allErrors}",
                ValidationErrors = fieldErrors
            };
        }

        var inboxItem = await _context.InboxItems
            .Include(i => i.Attachments)
            .FirstOrDefaultAsync(i => i.Id == dto.InboxItemId);

        if (inboxItem == null)
        {
            _logger.LogWarning("Attempted to convert non-existent inbox item with ID: {InboxItemId}", dto.InboxItemId);
            return new ProcessingResultDto
            {
                Success = false,
                ErrorMessage = "Inbox item not found"
            };
        }

        // Use explicit transaction to ensure atomicity - prevents duplicate actions on concurrent attempts
        await using var transaction = await BeginTransactionIfNeededAsync(_context);
        try
        {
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

            _context.ActionItems.Add(actionItem);
            await _context.SaveChangesAsync(); // Get actionItem.Id for attachments

            // Transfer attachments from inbox item to action item
            foreach (var attachment in inboxItem.Attachments)
            {
                attachment.InboxItemId = null;
                attachment.ActionItemId = actionItem.Id;
            }

            // Delete the inbox item - attachments are now on the action item
            _context.InboxItems.Remove(inboxItem);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            _logger.LogInformation("Successfully converted inbox item {InboxItemId} to action item {ActionItemId}",
                dto.InboxItemId, actionItem.Id);

            return new ProcessingResultDto
            {
                Success = true,
                Outcome = ProcessingOutcome.ConvertedToAction,
                ResultingEntityId = actionItem.Id
            };
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync();
            _logger.LogWarning("Inbox item {InboxItemId} was already processed by another operation", dto.InboxItemId);
            return new ProcessingResultDto
            {
                Success = false,
                ErrorMessage = "Inbox item was already processed"
            };
        }
    }

    public async Task<ProcessingResultDto> ConvertToProjectAsync(ConvertToProjectDto dto)
    {
        var inboxItem = await _context.InboxItems
            .Include(i => i.Attachments)
            .FirstOrDefaultAsync(i => i.Id == dto.InboxItemId);

        if (inboxItem == null)
        {
            return new ProcessingResultDto
            {
                Success = false,
                ErrorMessage = "Inbox item not found"
            };
        }

        // Use explicit transaction to ensure atomicity - prevents orphaned entities on concurrency failure
        await using var transaction = await BeginTransactionIfNeededAsync(_context);
        try
        {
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

            _context.Projects.Add(project);
            await _context.SaveChangesAsync();  // Get project.Id for initial action and attachments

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

            // Transfer attachments from inbox item to project
            foreach (var attachment in inboxItem.Attachments)
            {
                attachment.InboxItemId = null;
                attachment.ProjectId = project.Id;
            }

            // Delete the inbox item - attachments are now on the project
            _context.InboxItems.Remove(inboxItem);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return new ProcessingResultDto
            {
                Success = true,
                Outcome = ProcessingOutcome.ConvertedToProject,
                ResultingEntityId = project.Id
            };
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync();
            _logger.LogWarning("Inbox item {InboxItemId} was already processed by another operation", dto.InboxItemId);
            return new ProcessingResultDto
            {
                Success = false,
                ErrorMessage = "Inbox item was already processed"
            };
        }
    }

    public async Task<ProcessingResultDto> ConvertToSomedayMaybeAsync(ConvertToSomedayMaybeDto dto)
    {
        var inboxItem = await _context.InboxItems
            .Include(i => i.Attachments)
            .FirstOrDefaultAsync(i => i.Id == dto.InboxItemId);

        if (inboxItem == null)
        {
            return new ProcessingResultDto
            {
                Success = false,
                ErrorMessage = "Inbox item not found"
            };
        }

        // Use explicit transaction to ensure atomicity - prevents orphaned entities on concurrency failure
        await using var transaction = await BeginTransactionIfNeededAsync(_context);
        try
        {
            var somedayItem = new SomedayMaybeItem
            {
                Title = dto.Title,
                Description = dto.Description,
                Category = dto.Category,
                ReviewDate = dto.ReviewDate,
                Source = SourceMetadata.From(inboxItem.SourcePath, inboxItem.ExternalId, inboxItem.ExternalSource)
            };

            _context.SomedayMaybeItems.Add(somedayItem);
            await _context.SaveChangesAsync();  // Get somedayItem.Id for attachments

            // Transfer attachments from inbox item to someday/maybe item
            foreach (var attachment in inboxItem.Attachments)
            {
                attachment.InboxItemId = null;
                attachment.SomedayMaybeItemId = somedayItem.Id;
            }

            // Delete the inbox item (attachments have been transferred)
            _context.InboxItems.Remove(inboxItem);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return new ProcessingResultDto
            {
                Success = true,
                Outcome = ProcessingOutcome.SomedayMaybe,
                ResultingEntityId = somedayItem.Id
            };
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync();
            _logger.LogWarning("Inbox item {InboxItemId} was already processed by another operation", dto.InboxItemId);
            return new ProcessingResultDto
            {
                Success = false,
                ErrorMessage = "Inbox item was already processed"
            };
        }
    }

    public async Task<ProcessingResultDto> ConvertToReferenceAsync(ConvertToReferenceDto dto)
    {
        var inboxItem = await _context.InboxItems
            .Include(i => i.Attachments)
            .FirstOrDefaultAsync(i => i.Id == dto.InboxItemId);

        if (inboxItem == null)
        {
            return new ProcessingResultDto
            {
                Success = false,
                ErrorMessage = "Inbox item not found"
            };
        }

        // Use explicit transaction to ensure atomicity - prevents orphaned entities on concurrency failure
        await using var transaction = await BeginTransactionIfNeededAsync(_context);
        try
        {
            var referenceItem = new ReferenceItem
            {
                Title = dto.Title,
                Description = dto.Description,
                FilePath = dto.FilePath ?? inboxItem.SourcePath,
                Source = SourceMetadata.From(inboxItem.SourcePath, inboxItem.ExternalId, inboxItem.ExternalSource)
            };

            _context.ReferenceItems.Add(referenceItem);
            await _context.SaveChangesAsync();  // Get referenceItem.Id for tags and attachments

            // Transfer attachments from inbox item to reference item
            foreach (var attachment in inboxItem.Attachments)
            {
                attachment.InboxItemId = null;
                attachment.ReferenceItemId = referenceItem.Id;
            }

            // Add tags if provided - batch creation for better performance
            if (dto.Tags.Count > 0)
            {
                // Get existing tags in one query
                var existingTags = await _context.Tags
                    .Where(t => dto.Tags.Contains(t.Name))
                    .ToListAsync();

                var existingTagNames = existingTags.Select(t => t.Name).ToHashSet();
                var newTagNames = dto.Tags.Except(existingTagNames).ToList();

                // Create all new tags at once
                if (newTagNames.Count > 0)
                {
                    var newTags = newTagNames.Select(name => new Tag { Name = name }).ToList();
                    _context.Tags.AddRange(newTags);
                    await _context.SaveChangesAsync();  // Get tag.Id values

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

                _context.ReferenceTags.AddRange(referenceTags);
            }

            // Delete the inbox item - attachments are now on the reference item
            _context.InboxItems.Remove(inboxItem);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return new ProcessingResultDto
            {
                Success = true,
                Outcome = ProcessingOutcome.Reference,
                ResultingEntityId = referenceItem.Id
            };
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync();
            _logger.LogWarning("Inbox item {InboxItemId} was already processed by another operation", dto.InboxItemId);
            return new ProcessingResultDto
            {
                Success = false,
                ErrorMessage = "Inbox item was already processed"
            };
        }
    }

    public async Task<ProcessingResultDto> DeleteInboxItemAsync(Guid inboxItemId)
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

    public async Task<InboxItemDto?> UndoProcessingAsync(ProcessedItemRecord record)
    {
        _logger.LogInformation("Undoing processing: {Outcome} for item '{Title}'",
            record.Outcome, record.OriginalItem.Title);

        try
        {
            // Recreate the inbox item first (we need its ID for attachment transfer)
            var original = record.OriginalItem;
            var inboxItem = new InboxItem
            {
                Title = original.Title,
                Description = original.Description,
                Type = Enum.TryParse<InboxItemType>(original.Type, out var type) ? type : InboxItemType.Note,
                CapturedAt = original.CapturedAt,
                SourcePath = original.SourcePath,
                RawTitle = original.RawTitle,
                SuggestedContextId = original.SuggestedContextId,
                SuggestedProjectId = original.SuggestedProjectId,
                PendingProjectName = original.PendingProjectName,
                SuggestedPriority = original.SuggestedPriority,
                SuggestedTimeMinutes = original.SuggestedTimeMinutes,
                SuggestedDueDate = original.SuggestedDueDate,
                SuggestedDestination = original.SuggestedDestination
            };

            _context.InboxItems.Add(inboxItem);
            await _context.SaveChangesAsync(); // Get inboxItem.Id for attachment transfer

            // Transfer attachments back and delete the created entity
            if (record.CreatedEntityId.HasValue)
            {
                switch (record.Outcome)
                {
                    case ProcessingOutcome.ConvertedToAction:
                    case ProcessingOutcome.Delegated:
                        // Transfer attachments back to inbox item before deleting
                        var actionAttachments = await _context.Attachments
                            .Where(a => a.ActionItemId == record.CreatedEntityId.Value)
                            .ToListAsync();
                        foreach (var attachment in actionAttachments)
                        {
                            attachment.ActionItemId = null;
                            attachment.InboxItemId = inboxItem.Id;
                        }

                        var action = await _context.ActionItems.FindAsync(record.CreatedEntityId.Value);
                        if (action != null) _context.ActionItems.Remove(action);
                        break;

                    case ProcessingOutcome.ConvertedToProject:
                        // Transfer attachments back to inbox item before deleting
                        var projectAttachments = await _context.Attachments
                            .Where(a => a.ProjectId == record.CreatedEntityId.Value)
                            .ToListAsync();
                        foreach (var attachment in projectAttachments)
                        {
                            attachment.ProjectId = null;
                            attachment.InboxItemId = inboxItem.Id;
                        }

                        // Also delete any initial action created with the project
                        var projectActions = await _context.ActionItems
                            .Where(a => a.ProjectId == record.CreatedEntityId.Value)
                            .ToListAsync();
                        _context.ActionItems.RemoveRange(projectActions);

                        var project = await _context.Projects.FindAsync(record.CreatedEntityId.Value);
                        if (project != null) _context.Projects.Remove(project);
                        break;

                    case ProcessingOutcome.SomedayMaybe:
                        // Transfer attachments back to inbox item before deleting
                        var somedayAttachments = await _context.Attachments
                            .Where(a => a.SomedayMaybeItemId == record.CreatedEntityId.Value)
                            .ToListAsync();
                        foreach (var attachment in somedayAttachments)
                        {
                            attachment.SomedayMaybeItemId = null;
                            attachment.InboxItemId = inboxItem.Id;
                        }

                        var someday = await _context.SomedayMaybeItems.FindAsync(record.CreatedEntityId.Value);
                        if (someday != null) _context.SomedayMaybeItems.Remove(someday);
                        break;

                    case ProcessingOutcome.Reference:
                        // Transfer attachments back to inbox item before deleting
                        var referenceAttachments = await _context.Attachments
                            .Where(a => a.ReferenceItemId == record.CreatedEntityId.Value)
                            .ToListAsync();
                        foreach (var attachment in referenceAttachments)
                        {
                            attachment.ReferenceItemId = null;
                            attachment.InboxItemId = inboxItem.Id;
                        }

                        var refTags = await _context.ReferenceTags
                            .Where(rt => rt.ReferenceItemId == record.CreatedEntityId.Value)
                            .ToListAsync();
                        _context.ReferenceTags.RemoveRange(refTags);

                        var reference = await _context.ReferenceItems.FindAsync(record.CreatedEntityId.Value);
                        if (reference != null) _context.ReferenceItems.Remove(reference);
                        break;
                }
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully undid processing, recreated inbox item {Id}", inboxItem.Id);

            // Return the recreated item as DTO
            return new InboxItemDto
            {
                Id = inboxItem.Id,
                Title = inboxItem.Title,
                Description = inboxItem.Description,
                Type = inboxItem.Type.ToString(),
                CapturedAt = inboxItem.CapturedAt,
                SourcePath = inboxItem.SourcePath,
                RawTitle = inboxItem.RawTitle,
                SuggestedContextId = inboxItem.SuggestedContextId,
                SuggestedProjectId = inboxItem.SuggestedProjectId,
                PendingProjectName = inboxItem.PendingProjectName,
                SuggestedPriority = inboxItem.SuggestedPriority,
                SuggestedTimeMinutes = inboxItem.SuggestedTimeMinutes,
                SuggestedDueDate = inboxItem.SuggestedDueDate,
                SuggestedDestination = inboxItem.SuggestedDestination,
                AttachmentCount = await _context.Attachments.CountAsync(a => a.InboxItemId == inboxItem.Id)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to undo processing for item '{Title}'", record.OriginalItem.Title);
            return null;
        }
    }
}
