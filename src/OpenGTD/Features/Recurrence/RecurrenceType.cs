namespace OpenGTD.Features.Recurrence;

/// <summary>
/// The type of recurrence pattern.
/// </summary>
public enum RecurrenceType
{
    /// <summary>
    /// Fixed schedule - recurs on calendar dates regardless of completion date.
    /// Example: "every Monday", "first of month"
    /// </summary>
    Fixed = 0,

    /// <summary>
    /// Relative to completion - recurs N days/weeks/months after completion.
    /// Example: "1 week after completion"
    /// </summary>
    Relative = 1
}

/// <summary>
/// Frequency for fixed schedule recurrence patterns.
/// </summary>
public enum RecurrenceFrequency
{
    Daily = 0,
    Weekly = 1,
    Monthly = 2,
    Yearly = 3
}

/// <summary>
/// Days of the week as a flags enum for weekly recurrence.
/// </summary>
[Flags]
public enum DaysOfWeek
{
    None = 0,
    Sunday = 1,
    Monday = 2,
    Tuesday = 4,
    Wednesday = 8,
    Thursday = 16,
    Friday = 32,
    Saturday = 64,
    Weekdays = Monday | Tuesday | Wednesday | Thursday | Friday,
    Weekends = Saturday | Sunday,
    All = Sunday | Monday | Tuesday | Wednesday | Thursday | Friday | Saturday
}

/// <summary>
/// Unit of time for relative recurrence intervals.
/// </summary>
public enum IntervalUnit
{
    Days = 0,
    Weeks = 1,
    Months = 2
}
