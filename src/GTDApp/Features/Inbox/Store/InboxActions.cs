namespace GTDApp.Features.Inbox.Store;

// ═══════════════════════════════════════════════════════════════════════════════
// Load Actions
// ═══════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Dispatched to trigger loading of inbox items.
/// </summary>
public record LoadInboxAction;

/// <summary>
/// Dispatched when inbox items are successfully loaded.
/// </summary>
public record LoadInboxSuccessAction(IReadOnlyList<InboxItemDto> Items, int Count);

/// <summary>
/// Dispatched when loading inbox items fails.
/// </summary>
public record LoadInboxFailureAction(string Error);

// ═══════════════════════════════════════════════════════════════════════════════
// Create Actions
// ═══════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Dispatched to create a new inbox item.
/// </summary>
public record CreateInboxItemAction(string Title, string? Description = null);

/// <summary>
/// Dispatched when an inbox item is successfully created.
/// </summary>
public record CreateInboxItemSuccessAction(InboxItemDto Item);

/// <summary>
/// Dispatched when creating an inbox item fails.
/// </summary>
public record CreateInboxItemFailureAction(string Error);

// ═══════════════════════════════════════════════════════════════════════════════
// Delete Actions
// ═══════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Dispatched to delete an inbox item.
/// </summary>
public record DeleteInboxItemAction(int Id);

/// <summary>
/// Dispatched when an inbox item is successfully deleted.
/// </summary>
public record DeleteInboxItemSuccessAction(int Id);

/// <summary>
/// Dispatched when deleting an inbox item fails.
/// </summary>
public record DeleteInboxItemFailureAction(int Id, string Error);

// ═══════════════════════════════════════════════════════════════════════════════
// Processing Actions (dispatched by Processing feature)
// ═══════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Dispatched when an inbox item has been processed (converted to action, project, etc.).
/// This removes the item from the inbox state without needing to reload.
/// </summary>
public record InboxItemProcessedAction(int InboxItemId);
