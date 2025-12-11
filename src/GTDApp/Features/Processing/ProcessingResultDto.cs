namespace GTDApp.Features.Processing;

public class ProcessingResultDto
{
    public bool Success { get; set; }
    public ProcessingOutcome Outcome { get; set; }
    public int? ResultingEntityId { get; set; }
    public string? ErrorMessage { get; set; }
}
