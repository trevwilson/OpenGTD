using GTDApp.Features.Contexts;
using GTDApp.Features.Projects;
using GTDApp.Shared;

namespace GTDApp.Features.Inbox;

/// <summary>
/// Result of parsing inline metadata from inbox item text.
/// </summary>
public record ParseResult(
    /// <summary>
    /// Cleaned title with matched metadata tokens stripped.
    /// </summary>
    string CleanedTitle,

    /// <summary>
    /// Matched context ID from @contextname syntax.
    /// </summary>
    Guid? ContextId,

    /// <summary>
    /// Matched project ID from +projectname syntax.
    /// </summary>
    Guid? ProjectId,

    /// <summary>
    /// New project name from +new:name syntax.
    /// </summary>
    string? PendingProjectName,

    /// <summary>
    /// Priority from !high, !low, !1, etc. syntax.
    /// </summary>
    Priority? Priority,

    /// <summary>
    /// Time estimate in minutes from 5min, 30m, 2h syntax.
    /// </summary>
    int? TimeMinutes,

    /// <summary>
    /// Due date from due:friday, due:2025-01-15 syntax.
    /// </summary>
    DateOnly? DueDate,

    /// <summary>
    /// Destination from ~someday, ~ref, ~trash syntax.
    /// </summary>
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
    ParseResult Parse(string rawInput, IEnumerable<ContextDto> contexts, IEnumerable<ProjectDto> projects);
}
