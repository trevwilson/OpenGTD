using System.Globalization;
using System.Text.RegularExpressions;

namespace GTDApp.Web.Components.IR;

/// <summary>
/// Flexible date parser supporting multiple US-style formats.
/// </summary>
public static partial class DateParser
{
    /// <summary>
    /// Attempts to parse a date string in various formats.
    /// Returns null if the string cannot be parsed as a date.
    /// </summary>
    public static DateTime? TryParse(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return null;

        input = input.Trim();

        // Try each parser in order of specificity
        return TryParseIsoFormat(input)
            ?? TryParseSlashOrDashWithYear(input)
            ?? TryParseSlashOrDashNoYear(input)
            ?? TryParseMonthNameFormat(input);
    }

    /// <summary>
    /// ISO format: YYYY-MM-DD
    /// </summary>
    private static DateTime? TryParseIsoFormat(string input)
    {
        var match = IsoFormatRegex().Match(input);
        if (!match.Success) return null;

        var year = int.Parse(match.Groups[1].Value);
        var month = int.Parse(match.Groups[2].Value);
        var day = int.Parse(match.Groups[3].Value);

        return CreateDateIfValid(year, month, day);
    }

    /// <summary>
    /// Formats with year: M/D/YY, M/D/YYYY, M-D-YY, M-D-YYYY
    /// </summary>
    private static DateTime? TryParseSlashOrDashWithYear(string input)
    {
        var match = SlashDashWithYearRegex().Match(input);
        if (!match.Success) return null;

        var month = int.Parse(match.Groups[1].Value);
        var day = int.Parse(match.Groups[2].Value);
        var yearStr = match.Groups[3].Value;

        int year;
        if (yearStr.Length == 2)
        {
            // Two-digit year: assume 2000s for 00-99
            year = 2000 + int.Parse(yearStr);
        }
        else
        {
            year = int.Parse(yearStr);
        }

        return CreateDateIfValid(year, month, day);
    }

    /// <summary>
    /// Formats without year: M/D, M-D
    /// Uses smart year logic: if the date is in the past, use next year.
    /// </summary>
    private static DateTime? TryParseSlashOrDashNoYear(string input)
    {
        var match = SlashDashNoYearRegex().Match(input);
        if (!match.Success) return null;

        var month = int.Parse(match.Groups[1].Value);
        var day = int.Parse(match.Groups[2].Value);

        return CreateDateWithSmartYear(month, day);
    }

    /// <summary>
    /// Month name formats: "Jan 15", "January 15", "15 Jan", "15 January"
    /// </summary>
    private static DateTime? TryParseMonthNameFormat(string input)
    {
        // Try "Month Day" format
        var match = MonthDayRegex().Match(input);
        if (match.Success)
        {
            var monthName = match.Groups[1].Value;
            var day = int.Parse(match.Groups[2].Value);
            var month = ParseMonthName(monthName);
            if (month.HasValue)
                return CreateDateWithSmartYear(month.Value, day);
        }

        // Try "Day Month" format
        match = DayMonthRegex().Match(input);
        if (match.Success)
        {
            var day = int.Parse(match.Groups[1].Value);
            var monthName = match.Groups[2].Value;
            var month = ParseMonthName(monthName);
            if (month.HasValue)
                return CreateDateWithSmartYear(month.Value, day);
        }

        return null;
    }

    /// <summary>
    /// Parses a month name (full or abbreviated) to its number (1-12).
    /// </summary>
    private static int? ParseMonthName(string monthName)
    {
        var cultures = new[] { CultureInfo.InvariantCulture };

        foreach (var culture in cultures)
        {
            for (int i = 1; i <= 12; i++)
            {
                var fullName = culture.DateTimeFormat.GetMonthName(i);
                var abbr = culture.DateTimeFormat.GetAbbreviatedMonthName(i);

                if (string.Equals(monthName, fullName, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(monthName, abbr, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Creates a date with smart year selection:
    /// If the date has already passed this year, use next year.
    /// </summary>
    private static DateTime? CreateDateWithSmartYear(int month, int day)
    {
        var today = DateTime.Today;
        var thisYear = today.Year;

        var dateThisYear = CreateDateIfValid(thisYear, month, day);
        if (!dateThisYear.HasValue) return null;

        // If the date is in the past, roll to next year
        if (dateThisYear.Value < today)
        {
            return CreateDateIfValid(thisYear + 1, month, day);
        }

        return dateThisYear;
    }

    /// <summary>
    /// Creates a DateTime if the values form a valid date, otherwise returns null.
    /// </summary>
    private static DateTime? CreateDateIfValid(int year, int month, int day)
    {
        if (month < 1 || month > 12) return null;
        if (day < 1 || day > DateTime.DaysInMonth(year, month)) return null;
        if (year < 1 || year > 9999) return null;

        return new DateTime(year, month, day);
    }

    // Regex patterns using source generators for performance

    [GeneratedRegex(@"^(\d{4})-(\d{1,2})-(\d{1,2})$")]
    private static partial Regex IsoFormatRegex();

    [GeneratedRegex(@"^(\d{1,2})[/-](\d{1,2})[/-](\d{2,4})$")]
    private static partial Regex SlashDashWithYearRegex();

    [GeneratedRegex(@"^(\d{1,2})[/-](\d{1,2})$")]
    private static partial Regex SlashDashNoYearRegex();

    [GeneratedRegex(@"^([a-zA-Z]+)\s+(\d{1,2})$")]
    private static partial Regex MonthDayRegex();

    [GeneratedRegex(@"^(\d{1,2})\s+([a-zA-Z]+)$")]
    private static partial Regex DayMonthRegex();
}
