namespace OpenGTD.Features.Processing;

/// <summary>
/// Result of a processing operation (converting an inbox item to another entity type).
/// </summary>
public class ProcessingResultDto
{
    /// <summary>Whether the processing operation succeeded.</summary>
    public bool Success { get; set; }

    /// <summary>The type of outcome (Action, Project, SomedayMaybe, Reference, Deleted).</summary>
    public ProcessingOutcome Outcome { get; set; }

    /// <summary>The ID of the created entity (action, project, etc.), null for deletions.</summary>
    public Guid? ResultingEntityId { get; set; }

    /// <summary>Error message if the operation failed.</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Validation errors keyed by property name.
    /// Empty string key ("") contains general/cross-field errors.
    /// </summary>
    public Dictionary<string, List<string>> ValidationErrors { get; set; } = new();

    /// <summary>
    /// Returns true if there are any validation errors.
    /// </summary>
    public bool HasValidationErrors => ValidationErrors.Count > 0;
}
