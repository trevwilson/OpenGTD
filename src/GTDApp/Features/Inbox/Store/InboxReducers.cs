using Fluxor;

namespace GTDApp.Features.Inbox.Store;

/// <summary>
/// Pure reducer functions for inbox state transitions.
/// Each reducer takes the current state and an action, returning a new state.
/// </summary>
public static class InboxReducers
{
    // ═══════════════════════════════════════════════════════════════════════════════
    // Load Reducers
    // ═══════════════════════════════════════════════════════════════════════════════

    [ReducerMethod]
    public static InboxState ReduceLoadInbox(InboxState state, LoadInboxAction action) =>
        state with { IsLoading = true, Error = null };

    [ReducerMethod]
    public static InboxState ReduceLoadInboxSuccess(InboxState state, LoadInboxSuccessAction action) =>
        state with
        {
            Items = action.Items,
            UnprocessedCount = action.Count,
            IsLoading = false,
            HasLoaded = true,
            Error = null
        };

    [ReducerMethod]
    public static InboxState ReduceLoadInboxFailure(InboxState state, LoadInboxFailureAction action) =>
        state with
        {
            IsLoading = false,
            HasLoaded = true,
            Error = action.Error
        };

    // ═══════════════════════════════════════════════════════════════════════════════
    // Create Reducers
    // ═══════════════════════════════════════════════════════════════════════════════

    [ReducerMethod]
    public static InboxState ReduceCreateInboxItemSuccess(InboxState state, CreateInboxItemSuccessAction action) =>
        state with
        {
            Items = state.Items.Prepend(action.Item).ToArray(),
            UnprocessedCount = state.UnprocessedCount + 1,
            Error = null
        };

    [ReducerMethod]
    public static InboxState ReduceCreateInboxItemFailure(InboxState state, CreateInboxItemFailureAction action) =>
        state with { Error = action.Error };

    // ═══════════════════════════════════════════════════════════════════════════════
    // Delete Reducers
    // ═══════════════════════════════════════════════════════════════════════════════

    [ReducerMethod]
    public static InboxState ReduceDeleteInboxItemSuccess(InboxState state, DeleteInboxItemSuccessAction action) =>
        state with
        {
            Items = state.Items.Where(i => i.Id != action.Id).ToArray(),
            UnprocessedCount = Math.Max(0, state.UnprocessedCount - 1),
            Error = null
        };

    [ReducerMethod]
    public static InboxState ReduceDeleteInboxItemFailure(InboxState state, DeleteInboxItemFailureAction action) =>
        state with { Error = action.Error };

    // ═══════════════════════════════════════════════════════════════════════════════
    // Processing Reducers
    // ═══════════════════════════════════════════════════════════════════════════════

    [ReducerMethod]
    public static InboxState ReduceInboxItemProcessed(InboxState state, InboxItemProcessedAction action) =>
        state with
        {
            Items = state.Items.Where(i => i.Id != action.InboxItemId).ToArray(),
            UnprocessedCount = Math.Max(0, state.UnprocessedCount - 1)
        };
}
