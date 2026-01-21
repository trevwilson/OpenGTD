using System.Text.RegularExpressions;
using OpenGTD.Features.Contexts;
using OpenGTD.Features.Projects;
using OpenGTD.Shared;

namespace OpenGTD.Features.Inbox;

/// <summary>
/// Parses inline metadata syntax from inbox item text.
/// </summary>
public partial class InboxParserService : IInboxParserService
{
    // Token patterns - order matters for replacement
    [GeneratedRegex(@"\+new:(\S+)", RegexOptions.IgnoreCase)]
    private static partial Regex NewProjectPattern();

    [GeneratedRegex(@"[@](\S+)", RegexOptions.IgnoreCase)]
    private static partial Regex ContextPattern();

    [GeneratedRegex(@"[+#](\S+)", RegexOptions.IgnoreCase)]
    private static partial Regex ProjectPattern();

    // Note: longer alternatives must come before shorter ones (reference before ref)
    [GeneratedRegex(@"~(someday|later|maybe|reference|ref|trash|delete|action|project)", RegexOptions.IgnoreCase)]
    private static partial Regex DestinationPattern();

    [GeneratedRegex(@"!(high|urgent|low|normal|1|2|3|4)", RegexOptions.IgnoreCase)]
    private static partial Regex PriorityPattern();

    [GeneratedRegex(@"\b(\d+)\s*(min|m|minute|minutes)\b", RegexOptions.IgnoreCase)]
    private static partial Regex MinutesPattern();

    [GeneratedRegex(@"\b(\d+)\s*(h|hr|hour|hours)\b", RegexOptions.IgnoreCase)]
    private static partial Regex HoursPattern();

    [GeneratedRegex(@"\bdue:(\S+)", RegexOptions.IgnoreCase)]
    private static partial Regex DueDatePattern();

    public ParseResult Parse(string rawInput, IEnumerable<Context> contexts, IEnumerable<Project> projects)
    {
        if (string.IsNullOrWhiteSpace(rawInput))
        {
            return new ParseResult(string.Empty, null, null, null, null, null, null, null);
        }

        var workingText = rawInput;
        var contextLookup = contexts.ToDictionary(c => c.Name.ToLowerInvariant(), c => c.Id);
        var projectLookup = projects.ToDictionary(p => NormalizeForLookup(p.Title), p => p.Id);

        // Extract each token type, tracking what to strip
        var (pendingProjectName, textAfterNewProject) = ExtractNewProject(workingText);
        workingText = textAfterNewProject;

        var (contextId, textAfterContext) = ExtractContext(workingText, contextLookup);
        workingText = textAfterContext;

        var (projectId, textAfterProject) = ExtractProject(workingText, projectLookup);
        workingText = textAfterProject;

        var (destination, textAfterDestination) = ExtractDestination(workingText);
        workingText = textAfterDestination;

        var (priority, textAfterPriority) = ExtractPriority(workingText);
        workingText = textAfterPriority;

        var (timeMinutes, textAfterTime) = ExtractTimeEstimate(workingText);
        workingText = textAfterTime;

        var (dueDate, textAfterDue) = ExtractDueDate(workingText);
        workingText = textAfterDue;

        // Clean up extra whitespace
        var cleanedTitle = CleanWhitespace(workingText);

        return new ParseResult(
            cleanedTitle,
            contextId,
            projectId,
            pendingProjectName,
            priority,
            timeMinutes,
            dueDate,
            destination
        );
    }

    private static (string? PendingName, string RemainingText) ExtractNewProject(string text)
    {
        var match = NewProjectPattern().Match(text);
        if (match.Success)
        {
            var name = match.Groups[1].Value;
            var remaining = text.Remove(match.Index, match.Length);
            return (name, remaining);
        }
        return (null, text);
    }

    private static (Guid? ContextId, string RemainingText) ExtractContext(
        string text,
        Dictionary<string, Guid> contextLookup)
    {
        var matches = ContextPattern().Matches(text);

        // Process in reverse order so we can remove by index without affecting earlier indices
        // Last match wins for the actual value
        Guid? foundId = null;
        var workingText = text;

        foreach (Match match in matches.Cast<Match>().Reverse())
        {
            var contextName = match.Groups[1].Value.ToLowerInvariant();
            if (contextLookup.TryGetValue(contextName, out var id))
            {
                foundId ??= id; // First (last in original order) match wins
                workingText = workingText.Remove(match.Index, match.Length);
            }
            // If no match, leave the @token in the text
        }

        return (foundId, workingText);
    }

    private static (Guid? ProjectId, string RemainingText) ExtractProject(
        string text,
        Dictionary<string, Guid> projectLookup)
    {
        var matches = ProjectPattern().Matches(text);

        Guid? foundId = null;
        var workingText = text;

        foreach (Match match in matches.Cast<Match>().Reverse())
        {
            var projectName = NormalizeForLookup(match.Groups[1].Value);
            if (projectLookup.TryGetValue(projectName, out var id))
            {
                foundId ??= id;
                workingText = workingText.Remove(match.Index, match.Length);
            }
            // If no match, leave the +/# token in the text
        }

        return (foundId, workingText);
    }

    private static (ProcessingDestination? Destination, string RemainingText) ExtractDestination(string text)
    {
        var match = DestinationPattern().Match(text);
        if (match.Success)
        {
            var destName = match.Groups[1].Value.ToLowerInvariant();
            var destination = destName switch
            {
                "someday" or "later" or "maybe" => ProcessingDestination.SomedayMaybe,
                "ref" or "reference" => ProcessingDestination.Reference,
                "trash" or "delete" => ProcessingDestination.Trash,
                "action" => ProcessingDestination.Action,
                "project" => ProcessingDestination.Project,
                _ => (ProcessingDestination?)null
            };

            if (destination.HasValue)
            {
                var remaining = text.Remove(match.Index, match.Length);
                return (destination, remaining);
            }
        }
        return (null, text);
    }

    private static (Priority? Priority, string RemainingText) ExtractPriority(string text)
    {
        var match = PriorityPattern().Match(text);
        if (match.Success)
        {
            var prioName = match.Groups[1].Value.ToLowerInvariant();
            var priority = prioName switch
            {
                "high" or "3" => Shared.Priority.High,
                "urgent" or "4" => Shared.Priority.Urgent,
                "low" or "1" => Shared.Priority.Low,
                "normal" or "2" => Shared.Priority.Normal,
                _ => (Priority?)null
            };

            if (priority.HasValue)
            {
                var remaining = text.Remove(match.Index, match.Length);
                return (priority, remaining);
            }
        }
        return (null, text);
    }

    private static (int? Minutes, string RemainingText) ExtractTimeEstimate(string text)
    {
        // Check hours first
        var hoursMatch = HoursPattern().Match(text);
        if (hoursMatch.Success && int.TryParse(hoursMatch.Groups[1].Value, out var hours))
        {
            var remaining = text.Remove(hoursMatch.Index, hoursMatch.Length);
            return (hours * 60, remaining);
        }

        // Check minutes
        var minutesMatch = MinutesPattern().Match(text);
        if (minutesMatch.Success && int.TryParse(minutesMatch.Groups[1].Value, out var minutes))
        {
            var remaining = text.Remove(minutesMatch.Index, minutesMatch.Length);
            return (minutes, remaining);
        }

        return (null, text);
    }

    private static (DateOnly? DueDate, string RemainingText) ExtractDueDate(string text)
    {
        var match = DueDatePattern().Match(text);
        if (!match.Success) return (null, text);

        var dateStr = match.Groups[1].Value.ToLowerInvariant();
        var today = DateOnly.FromDateTime(DateTime.Today);

        DateOnly? parsed = dateStr switch
        {
            "today" => today,
            "tomorrow" => today.AddDays(1),
            "monday" => GetNextWeekday(today, DayOfWeek.Monday),
            "tuesday" => GetNextWeekday(today, DayOfWeek.Tuesday),
            "wednesday" => GetNextWeekday(today, DayOfWeek.Wednesday),
            "thursday" => GetNextWeekday(today, DayOfWeek.Thursday),
            "friday" => GetNextWeekday(today, DayOfWeek.Friday),
            "saturday" => GetNextWeekday(today, DayOfWeek.Saturday),
            "sunday" => GetNextWeekday(today, DayOfWeek.Sunday),
            "next-week" => today.AddDays(7),
            "next-month" => today.AddMonths(1),
            _ => TryParseIsoDate(dateStr)
        };

        if (parsed.HasValue)
        {
            var remaining = text.Remove(match.Index, match.Length);
            return (parsed, remaining);
        }

        return (null, text);
    }

    private static DateOnly GetNextWeekday(DateOnly from, DayOfWeek dayOfWeek)
    {
        var daysUntil = ((int)dayOfWeek - (int)from.DayOfWeek + 7) % 7;
        if (daysUntil == 0) daysUntil = 7; // If today is the day, get next week's
        return from.AddDays(daysUntil);
    }

    private static DateOnly? TryParseIsoDate(string dateStr)
    {
        if (DateOnly.TryParse(dateStr, out var date))
        {
            return date;
        }
        return null;
    }

    private static string NormalizeForLookup(string name)
    {
        // Normalize: lowercase, replace spaces with hyphens for matching
        return name.ToLowerInvariant().Replace(' ', '-');
    }

    private static string CleanWhitespace(string text)
    {
        // Replace multiple spaces with single space, trim
        return WhitespaceRegex().Replace(text.Trim(), " ");
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
