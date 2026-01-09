using GTDApp.Features.Contexts;
using GTDApp.Features.Projects;
using GTDApp.Shared.Exceptions;
using GTDApp.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GTDApp.Features.Inbox;

public class InboxService : IInboxService
{
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly IInboxParserService _parser;
    private readonly IContextService _contextService;
    private readonly IProjectService _projectService;
    private readonly ILogger<InboxService> _logger;

    public event Func<Task>? OnChange;

    public InboxService(
        IDbContextFactory<GTDDbContext> contextFactory,
        IInboxParserService parser,
        IContextService contextService,
        IProjectService projectService,
        ILogger<InboxService> logger)
    {
        _contextFactory = contextFactory;
        _parser = parser;
        _contextService = contextService;
        _projectService = projectService;
        _logger = logger;
    }

    public async Task NotifyChangeAsync()
    {
        if (OnChange != null)
        {
            await OnChange.Invoke();
        }
    }

    public async Task<List<InboxItemDto>> GetUnprocessedItemsAsync()
    {
        using var context = _contextFactory.CreateDbContext();
        // All items in inbox are unprocessed - processed items are deleted
        var items = await context.InboxItems
            .Include(i => i.SuggestedContext)
            .Include(i => i.SuggestedProject)
            .Include(i => i.Attachments)
            .OrderBy(i => i.CapturedAt)
            .ToListAsync();

        return items.Select(MapToDto).ToList();
    }

    public async Task<InboxItemDto?> GetNextUnprocessedItemAsync()
    {
        using var context = _contextFactory.CreateDbContext();
        // All items in inbox are unprocessed - processed items are deleted
        var item = await context.InboxItems
            .Include(i => i.SuggestedContext)
            .Include(i => i.SuggestedProject)
            .Include(i => i.Attachments)
            .OrderBy(i => i.CapturedAt)
            .FirstOrDefaultAsync();

        return item == null ? null : MapToDto(item);
    }

    public async Task<InboxItemDto?> GetByIdAsync(Guid id)
    {
        using var context = _contextFactory.CreateDbContext();
        var item = await context.InboxItems
            .Include(i => i.SuggestedContext)
            .Include(i => i.SuggestedProject)
            .Include(i => i.Attachments)
            .FirstOrDefaultAsync(i => i.Id == id);

        return item == null ? null : MapToDto(item);
    }

    public async Task<InboxItemDto> CreateAsync(string title, string? description = null)
    {
        return await CreateAsync(new CreateInboxItemDto
        {
            Title = title,
            Description = description,
            Type = InboxItemType.Note
        });
    }

    public async Task<InboxItemDto> CreateAsync(CreateInboxItemDto dto)
    {
        _logger.LogInformation("Creating new inbox item with title: {Title}, type: {Type}", dto.Title, dto.Type);

        // Parse inline metadata from title
        var contexts = await _contextService.GetActiveContextsAsync();
        var projects = await _projectService.GetActiveProjectsAsync();
        var parseResult = _parser.Parse(dto.Title, contexts, projects);

        _logger.LogDebug(
            "Parsed inbox item: cleaned='{CleanedTitle}', context={ContextId}, project={ProjectId}, pending={PendingProject}",
            parseResult.CleanedTitle,
            parseResult.ContextId,
            parseResult.ProjectId,
            parseResult.PendingProjectName);

        using var context = _contextFactory.CreateDbContext();
        var item = new InboxItem
        {
            Title = parseResult.CleanedTitle,
            RawTitle = dto.Title != parseResult.CleanedTitle ? dto.Title : null, // Only store if different
            Description = dto.Description,
            Type = dto.Type,
            SourcePath = dto.SourcePath,
            ExternalId = dto.ExternalId,
            ExternalSource = dto.ExternalSource,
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

        context.InboxItems.Add(item);
        await context.SaveChangesAsync();

        _logger.LogInformation("Created inbox item with ID: {InboxItemId}", item.Id);

        // Reload with navigation properties for DTO mapping
        await context.Entry(item).Reference(i => i.SuggestedContext).LoadAsync();
        await context.Entry(item).Reference(i => i.SuggestedProject).LoadAsync();

        await NotifyChangeAsync();

        return MapToDto(item);
    }

    public async Task DeleteAsync(Guid id)
    {
        _logger.LogInformation("Deleting inbox item with ID: {InboxItemId}", id);

        using var context = _contextFactory.CreateDbContext();
        var item = await context.InboxItems.FindAsync(id);
        if (item == null)
        {
            _logger.LogWarning("Attempted to delete non-existent inbox item with ID: {InboxItemId}", id);
            throw new EntityNotFoundException("InboxItem", id);
        }

        context.InboxItems.Remove(item);
        await context.SaveChangesAsync();
        _logger.LogInformation("Deleted inbox item with ID: {InboxItemId}", id);

        await NotifyChangeAsync();
    }

    public async Task<int> GetUnprocessedCountAsync()
    {
        using var context = _contextFactory.CreateDbContext();
        // All items in inbox are unprocessed - processed items are deleted
        return await context.InboxItems.CountAsync();
    }

    private static InboxItemDto MapToDto(InboxItem item) => new()
    {
        Id = item.Id,
        Title = item.Title,
        Description = item.Description,
        Type = item.Type.ToString(),
        CapturedAt = item.CapturedAt,
        SourcePath = item.SourcePath,
        // Parsed suggestions
        RawTitle = item.RawTitle,
        SuggestedContextId = item.SuggestedContextId,
        SuggestedContextName = item.SuggestedContext?.DisplayName,
        SuggestedProjectId = item.SuggestedProjectId,
        SuggestedProjectTitle = item.SuggestedProject?.Title,
        PendingProjectName = item.PendingProjectName,
        SuggestedPriority = item.SuggestedPriority,
        SuggestedTimeMinutes = item.SuggestedTimeMinutes,
        SuggestedDueDate = item.SuggestedDueDate,
        SuggestedDestination = item.SuggestedDestination,
        AttachmentCount = item.Attachments?.Count ?? 0
    };
}
