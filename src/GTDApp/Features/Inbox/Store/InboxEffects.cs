using Fluxor;
using Microsoft.Extensions.Logging;

namespace GTDApp.Features.Inbox.Store;

/// <summary>
/// Effects handle side effects (database calls) and dispatch follow-up actions.
/// Effects are triggered by actions and call the existing IInboxService.
/// </summary>
public class InboxEffects
{
    private readonly IInboxService _inboxService;
    private readonly ILogger<InboxEffects> _logger;

    public InboxEffects(IInboxService inboxService, ILogger<InboxEffects> logger)
    {
        _inboxService = inboxService;
        _logger = logger;
    }

    [EffectMethod]
    public async Task HandleLoadInbox(LoadInboxAction action, IDispatcher dispatcher)
    {
        try
        {
            var items = await _inboxService.GetUnprocessedItemsAsync();
            var count = await _inboxService.GetUnprocessedCountAsync();
            dispatcher.Dispatch(new LoadInboxSuccessAction(items, count));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load inbox items");
            dispatcher.Dispatch(new LoadInboxFailureAction(ex.Message));
        }
    }

    [EffectMethod]
    public async Task HandleCreateInboxItem(CreateInboxItemAction action, IDispatcher dispatcher)
    {
        try
        {
            _logger.LogDebug("Creating inbox item: {Title}", action.Title);

            var item = await _inboxService.CreateAsync(action.Title, action.Description);

            dispatcher.Dispatch(new CreateInboxItemSuccessAction(item));

            _logger.LogDebug("Created inbox item with ID {Id}", item.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create inbox item: {Title}", action.Title);
            dispatcher.Dispatch(new CreateInboxItemFailureAction(ex.Message));
        }
    }

    [EffectMethod]
    public async Task HandleDeleteInboxItem(DeleteInboxItemAction action, IDispatcher dispatcher)
    {
        try
        {
            _logger.LogDebug("Deleting inbox item {Id}", action.Id);

            await _inboxService.DeleteAsync(action.Id);

            dispatcher.Dispatch(new DeleteInboxItemSuccessAction(action.Id));

            _logger.LogDebug("Deleted inbox item {Id}", action.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete inbox item {Id}", action.Id);
            dispatcher.Dispatch(new DeleteInboxItemFailureAction(action.Id, ex.Message));
        }
    }
}
