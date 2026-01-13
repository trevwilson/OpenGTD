namespace OpenGTD.Features.Actions;

/// <summary>
/// Energy level required for a task.
/// Useful for filtering tasks based on current energy/focus state.
/// </summary>
public enum EnergyLevel
{
    /// <summary>
    /// Low energy tasks - can be done when tired.
    /// </summary>
    Low = 1,

    /// <summary>
    /// Normal energy tasks.
    /// </summary>
    Medium = 2,

    /// <summary>
    /// High energy/focus tasks - best when fully alert.
    /// </summary>
    High = 3
}
