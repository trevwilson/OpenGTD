using OpenGTD.Features.Contexts;
using OpenGTD.Features.Projects;
using OpenGTD.Shared.Exceptions;
using OpenGTD.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace OpenGTD.Features.Inbox;

public class InboxService : IInboxService
{
    private readonly GTDDbContext _context;
    private readonly IInboxParserService _parser;
    private readonly IContextService _contextService;
    private readonly IProjectService _projectService;
    private readonly ILogger<InboxService> _logger;

    public InboxService(
        GTDDbContext context,
        IInboxParserService parser,
        IContextService contextService,
        IProjectService projectService,
        ILogger<InboxService> logger)
    {
        _context = context;
        _parser = parser;
        _contextService = contextService;
        _projectService = projectService;
        _logger = logger;
    }

    public async Task<List<InboxItem>> GetUnprocessedItemsAsync()
    {
        // All items in inbox are unprocessed - processed items are deleted
        var items = await _context.InboxItems
            .Include(i => i.SuggestedContext)
            .Include(i => i.SuggestedProject)
            .Include(i => i.Attachments)
            .OrderBy(i => i.CapturedAt)
            .ToListAsync();

        foreach (var item in items)
        {
            PopulateComputed(item);
        }

        return items;
    }

    public async Task<InboxItem?> GetNextUnprocessedItemAsync()
    {
        // All items in inbox are unprocessed - processed items are deleted
        var item = await _context.InboxItems
            .Include(i => i.SuggestedContext)
            .Include(i => i.SuggestedProject)
            .Include(i => i.Attachments)
            .OrderBy(i => i.CapturedAt)
            .FirstOrDefaultAsync();

        if (item != null)
        {
            PopulateComputed(item);
        }

        return item;
    }

    public async Task<InboxItem?> GetByIdAsync(Guid id)
    {
        var item = await _context.InboxItems
            .Include(i => i.SuggestedContext)
            .Include(i => i.SuggestedProject)
            .Include(i => i.Attachments)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (item != null)
        {
            PopulateComputed(item);
        }

        return item;
    }

    public async Task<InboxItem> CreateAsync(string title, string? description = null)
    {
        return await CreateAsync(new InboxItem
        {
            Title = title,
            Description = description,
            Type = InboxItemType.Note
        });
    }

    public async Task<InboxItem> CreateAsync(InboxItem input)
    {
        _logger.LogInformation("Creating new inbox item with title: {Title}, type: {Type}", input.Title, input.Type);

        // Parse inline metadata from title
        var contexts = await _contextService.GetActiveContextsAsync();
        var projects = await _projectService.GetActiveProjectsAsync();
        var parseResult = _parser.Parse(input.Title, contexts, projects);

        _logger.LogDebug(
            "Parsed inbox item: cleaned='{CleanedTitle}', context={ContextId}, project={ProjectId}, pending={PendingProject}",
            parseResult.CleanedTitle,
            parseResult.ContextId,
            parseResult.ProjectId,
            parseResult.PendingProjectName);

        // Check for duplicate ID if client provides one
        var itemId = input.Id != Guid.Empty ? input.Id : Guid.NewGuid();
        if (input.Id != Guid.Empty)
        {
            var exists = await _context.InboxItems.AnyAsync(i => i.Id == input.Id);
            if (exists)
            {
                _logger.LogWarning("Client provided duplicate inbox item ID: {InboxItemId}", input.Id);
                throw new InvalidOperationException($"Inbox item with ID {input.Id} already exists");
            }
        }

        var item = new InboxItem
        {
            // Preserve client-provided ID for PowerSync compatibility
            Id = itemId,
            Title = parseResult.CleanedTitle,
            RawTitle = input.Title != parseResult.CleanedTitle ? input.Title : null, // Only store if different
            Description = input.Description,
            Type = input.Type,
            SourcePath = input.SourcePath,
            ExternalId = input.ExternalId,
            ExternalSource = input.ExternalSource,
            CapturedAt = DateTime.UtcNow,
            // Parsed suggestions
            SuggestedContextId = parseResult.ContextId,
            SuggestedProjectId = parseResult.ProjectId,
            PendingProjectName = parseResult.PendingProjectName,
            SuggestedPriority = parseResult.Priority,
            SuggestedTimeMinutes = parseResult.TimeMinutes,
            SuggestedDueDate = parseResult.DueDate,
            SuggestedDestination = parseResult.Destination
        };

        _context.InboxItems.Add(item);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Created inbox item with ID: {InboxItemId}", item.Id);

        // Reload with navigation properties
        await _context.Entry(item).Reference(i => i.SuggestedContext).LoadAsync();
        await _context.Entry(item).Reference(i => i.SuggestedProject).LoadAsync();

        PopulateComputed(item);
        return item;
    }

    public async Task DeleteAsync(Guid id)
    {
        _logger.LogInformation("Deleting inbox item with ID: {InboxItemId}", id);

        var item = await _context.InboxItems.FindAsync(id);
        if (item == null)
        {
            _logger.LogWarning("Attempted to delete non-existent inbox item with ID: {InboxItemId}", id);
            throw new EntityNotFoundException("InboxItem", id);
        }

        _context.InboxItems.Remove(item);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Deleted inbox item with ID: {InboxItemId}", id);
    }

    public async Task<int> GetUnprocessedCountAsync()
    {
        // All items in inbox are unprocessed - processed items are deleted
        return await _context.InboxItems.CountAsync();
    }

    /// <summary>
    /// Populates the computed [NotMapped] properties.
    /// </summary>
    private static void PopulateComputed(InboxItem item)
    {
        item.SuggestedContextName = item.SuggestedContext?.DisplayName;
        item.SuggestedProjectTitle = item.SuggestedProject?.Title;
        item.AttachmentCount = item.Attachments?.Count ?? 0;
    }
}
