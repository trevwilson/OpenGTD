using GTDApp.Domain.Enums;

namespace GTDApp.Application.DTOs;

public class ActionItemDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? ContextId { get; set; }
    public string? ContextName { get; set; }
    public int? ProjectId { get; set; }
    public string? ProjectTitle { get; set; }
    public ActionItemStatus Status { get; set; }
    public Priority Priority { get; set; }
    public EnergyLevel? EnergyLevel { get; set; }
    public int? EstimatedMinutes { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? Deadline { get; set; }
    public bool IsNextAction { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    // Dependencies
    /// <summary>
    /// Tasks that must be completed before this one can be worked on.
    /// </summary>
    public List<TaskDependencyDto> Prerequisites { get; set; } = new();

    /// <summary>
    /// Tasks that depend on this one being completed.
    /// </summary>
    public List<TaskDependencyDto> Dependents { get; set; } = new();

    /// <summary>
    /// Whether this task is blocked by incomplete prerequisites.
    /// This is computed by the service layer based on prerequisite task statuses.
    /// </summary>
    public bool IsBlocked { get; set; }
}
