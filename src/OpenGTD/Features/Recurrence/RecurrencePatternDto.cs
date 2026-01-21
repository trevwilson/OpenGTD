using OpenGTD.Features.Actions;
using OpenGTD.Shared;

namespace OpenGTD.Features.Recurrence;

/// <summary>
/// DTO for creating or updating a recurrence pattern.
/// </summary>
public class CreateRecurrencePatternDto
{
    // Recurrence type
    public RecurrenceType Type { get; set; }

    // Fixed schedule fields
    public RecurrenceFrequency? Frequency { get; set; }
    public int FixedInterval { get; set; } = 1;
    public DaysOfWeek? DaysOfWeek { get; set; }
    public int? DayOfMonth { get; set; }
    public int? WeekOfMonth { get; set; }
    public int? MonthOfYear { get; set; }

    // Relative fields
    public int? IntervalValue { get; set; }
    public IntervalUnit? IntervalUnit { get; set; }

    // Timing
    public TimeOnly? StartTime { get; set; }

    // Termination
    public DateTime? EndDate { get; set; }
    public int? MaxOccurrences { get; set; }

    // Template data
    public required string TemplateTitle { get; set; }
    public string? TemplateDescription { get; set; }
    public Guid? TemplateContextId { get; set; }
    public Guid? TemplateProjectId { get; set; }
    public Priority TemplatePriority { get; set; } = Priority.None;
    public EnergyLevel? TemplateEnergyLevel { get; set; }
    public int? TemplateEstimatedMinutes { get; set; }
    public bool TemplateIsNextAction { get; set; }

}

/// <summary>
/// DTO for creating a recurrence pattern from PowerSync sync.
/// </summary>
public class CreateRecurrencePatternFromSyncDto
{
    // Base entity fields
    public Guid Id { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? ModifiedAt { get; set; }

    // Recurrence type
    public RecurrenceType Type { get; set; }

    // Fixed schedule fields
    public RecurrenceFrequency? Frequency { get; set; }
    public int FixedInterval { get; set; } = 1;
    public DaysOfWeek? DaysOfWeek { get; set; }
    public int? DayOfMonth { get; set; }
    public int? WeekOfMonth { get; set; }
    public int? MonthOfYear { get; set; }

    // Relative fields
    public int? IntervalValue { get; set; }
    public IntervalUnit? IntervalUnit { get; set; }

    // Timing
    public TimeOnly? StartTime { get; set; }

    // Termination
    public DateTime? EndDate { get; set; }
    public int? MaxOccurrences { get; set; }

    // State
    public int OccurrenceCount { get; set; }
    public bool IsActive { get; set; } = true;
    public Guid? CurrentActionItemId { get; set; }

    // Template data
    public required string TemplateTitle { get; set; }
    public string? TemplateDescription { get; set; }
    public Guid? TemplateContextId { get; set; }
    public Guid? TemplateProjectId { get; set; }
    public Priority TemplatePriority { get; set; } = Priority.None;
    public EnergyLevel? TemplateEnergyLevel { get; set; }
    public int? TemplateEstimatedMinutes { get; set; }
    public bool TemplateIsNextAction { get; set; }
}

/// <summary>
/// DTO for updating an existing recurrence pattern.
/// </summary>
public class UpdateRecurrencePatternDto
{
    // Recurrence type
    public RecurrenceType Type { get; set; }

    // Fixed schedule fields
    public RecurrenceFrequency? Frequency { get; set; }
    public int FixedInterval { get; set; } = 1;
    public DaysOfWeek? DaysOfWeek { get; set; }
    public int? DayOfMonth { get; set; }
    public int? WeekOfMonth { get; set; }
    public int? MonthOfYear { get; set; }

    // Relative fields
    public int? IntervalValue { get; set; }
    public IntervalUnit? IntervalUnit { get; set; }

    // Timing
    public TimeOnly? StartTime { get; set; }

    // Termination
    public DateTime? EndDate { get; set; }
    public int? MaxOccurrences { get; set; }

    // Template data
    public required string TemplateTitle { get; set; }
    public string? TemplateDescription { get; set; }
    public Guid? TemplateContextId { get; set; }
    public Guid? TemplateProjectId { get; set; }
    public Priority TemplatePriority { get; set; } = Priority.None;
    public EnergyLevel? TemplateEnergyLevel { get; set; }
    public int? TemplateEstimatedMinutes { get; set; }
    public bool TemplateIsNextAction { get; set; }
}

/// <summary>
/// DTO for updating a recurrence pattern from PowerSync sync.
/// </summary>
public class UpdateRecurrencePatternFromSyncDto : CreateRecurrencePatternFromSyncDto
{
}
