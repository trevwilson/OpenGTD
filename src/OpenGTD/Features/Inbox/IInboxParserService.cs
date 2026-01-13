using OpenGTD.Features.Contexts;
using OpenGTD.Features.Projects;
using OpenGTD.Shared;

namespace OpenGTD.Features.Inbox;

/// <summary>
/// Result of parsing inline metadata from inbox item text.
/// </summary>
/// <param name="CleanedTitle">Cleaned title with matched metadata tokens stripped.</param>
/// <param name="ContextId">Matched context ID from @contextname syntax.</param>
/// <param name="ProjectId">Matched project ID from +projectname syntax.</param>
/// <param name="PendingProjectName">New project name from +new:name syntax.</param>
/// <param name="Priority">Priority from !high, !low, !1, etc. syntax.</param>
/// <param name="TimeMinutes">Time estimate in minutes from 5min, 30m, 2h syntax.</param>
/// <param name="DueDate">Due date from due:friday, due:2025-01-15 syntax.</param>
/// <param name="Destination">Destination from ~someday, ~ref, ~trash syntax.</param>
public record ParseResult(
    string CleanedTitle,
    Guid? ContextId,
    Guid? ProjectId,
    string? PendingProjectName,
    Priority? Priority,
    int? TimeMinutes,
    DateOnly? DueDate,
    ProcessingDestination? Destination
);

/// <summary>
/// Parses inline metadata syntax from inbox item text.
/// </summary>
public interface IInboxParserService
{
    /// <summary>
    /// Parse the raw input text to extract metadata tokens.
    /// </summary>
    /// <param name="rawInput">The raw text as entered by the user.</param>
    /// <param name="contexts">Available contexts for matching @context tokens.</param>
    /// <param name="projects">Available projects for matching +project tokens.</param>
    /// <returns>Parse result with cleaned title and extracted metadata.</returns>
    ParseResult Parse(string rawInput, IEnumerable<Context> contexts, IEnumerable<Project> projects);
}
