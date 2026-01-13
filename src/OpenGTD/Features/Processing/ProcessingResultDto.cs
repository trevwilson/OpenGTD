namespace OpenGTD.Features.Processing;

public class ProcessingResultDto
{
    public bool Success { get; set; }
    public ProcessingOutcome Outcome { get; set; }
    public Guid? ResultingEntityId { get; set; }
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
