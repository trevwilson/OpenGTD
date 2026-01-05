namespace GTDApp.Web.Components.IR;

/// <summary>
/// Represents a quick-select date preset with a label and date factory.
/// The factory function ensures relative dates (Today, Tomorrow) compute correctly at selection time.
/// </summary>
public record DatePreset(string Label, Func<DateTime> DateFactory)
{
    /// <summary>
    /// Gets the current date value from the factory.
    /// </summary>
    public DateTime GetDate() => DateFactory();

    // Common preset factories

    public static DatePreset Today() => new("Today", () => DateTime.Today);

    public static DatePreset Tomorrow() => new("Tomorrow", () => DateTime.Today.AddDays(1));

    public static DatePreset NextMonday() => new("Next Monday", GetNextWeekday(DayOfWeek.Monday));

    public static DatePreset EndOfWeek() => new("End of week", GetEndOfWeek);

    public static DatePreset DaysFromNow(int days, string? label = null)
        => new(label ?? $"In {days} days", () => DateTime.Today.AddDays(days));

    public static DatePreset WeeksFromNow(int weeks, string? label = null)
        => new(label ?? $"In {weeks} week{(weeks == 1 ? "" : "s")}", () => DateTime.Today.AddDays(weeks * 7));

    public static DatePreset MonthsFromNow(int months, string? label = null)
        => new(label ?? $"In {months} month{(months == 1 ? "" : "s")}", () => DateTime.Today.AddMonths(months));

    public static DatePreset StartOfNextMonth()
        => new("Start of next month", () => new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(1));

    /// <summary>
    /// Universal default presets when none specified.
    /// </summary>
    public static List<DatePreset> DefaultPresets =>
    [
        Today(),
        Tomorrow(),
        NextMonday(),
        WeeksFromNow(1),
        MonthsFromNow(1)
    ];

    // Helper functions

    private static Func<DateTime> GetNextWeekday(DayOfWeek dayOfWeek)
    {
        return () =>
        {
            var today = DateTime.Today;
            var daysUntil = ((int)dayOfWeek - (int)today.DayOfWeek + 7) % 7;
            // If today is that day, go to next week
            if (daysUntil == 0) daysUntil = 7;
            return today.AddDays(daysUntil);
        };
    }

    private static DateTime GetEndOfWeek()
    {
        var today = DateTime.Today;
        // End of week = upcoming Sunday (or today if Sunday)
        var daysUntilSunday = ((int)DayOfWeek.Sunday - (int)today.DayOfWeek + 7) % 7;
        if (daysUntilSunday == 0) daysUntilSunday = 7; // Next Sunday if today is Sunday
        return today.AddDays(daysUntilSunday);
    }
}
