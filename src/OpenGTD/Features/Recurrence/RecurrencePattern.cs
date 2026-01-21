using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using OpenGTD.Features.Actions;
using OpenGTD.Features.Contexts;
using OpenGTD.Features.Projects;
using OpenGTD.Shared;

namespace OpenGTD.Features.Recurrence;

/// <summary>
/// A recurrence pattern that defines when and how tasks repeat.
/// Acts as a template for spawning new ActionItem instances.
/// </summary>
public class RecurrencePattern : BaseEntity
{
    #region Recurrence Type

    /// <summary>
    /// Type of recurrence: Fixed (calendar-based) or Relative (completion-based).
    /// </summary>
    [Required]
    public RecurrenceType Type { get; set; }

    #endregion

    #region Fixed Schedule Fields

    /// <summary>
    /// Frequency for fixed schedules (Daily, Weekly, Monthly, Yearly).
    /// Only used when Type is Fixed.
    /// </summary>
    public RecurrenceFrequency? Frequency { get; set; }

    /// <summary>
    /// Interval between occurrences (e.g., every 2 weeks).
    /// Default is 1. Only used when Type is Fixed.
    /// </summary>
    public int FixedInterval { get; set; } = 1;

    /// <summary>
    /// Days of the week for weekly recurrence.
    /// Flags enum allowing multiple days (e.g., Monday | Wednesday | Friday).
    /// Only used when Frequency is Weekly.
    /// </summary>
    public DaysOfWeek? DaysOfWeek { get; set; }

    /// <summary>
    /// Day of the month for monthly recurrence (1-31).
    /// If set with WeekOfMonth, uses "Nth weekday" pattern instead.
    /// </summary>
    [Range(1, 31)]
    public int? DayOfMonth { get; set; }

    /// <summary>
    /// Week of the month for "2nd Tuesday" style patterns (1-5).
    /// Use with DaysOfWeek to specify which weekday.
    /// </summary>
    [Range(1, 5)]
    public int? WeekOfMonth { get; set; }

    /// <summary>
    /// Month of the year for yearly recurrence (1-12).
    /// </summary>
    [Range(1, 12)]
    public int? MonthOfYear { get; set; }

    #endregion

    #region Relative Fields

    /// <summary>
    /// Number of units after completion for relative recurrence.
    /// Example: IntervalValue=2, IntervalUnit=Weeks means "2 weeks after completion".
    /// </summary>
    [Range(1, 365)]
    public int? IntervalValue { get; set; }

    /// <summary>
    /// Unit of time for relative recurrence intervals.
    /// </summary>
    public IntervalUnit? IntervalUnit { get; set; }

    #endregion

    #region Timing

    /// <summary>
    /// Time of day for the task (optional).
    /// </summary>
    public TimeOnly? StartTime { get; set; }

    #endregion

    #region Termination

    /// <summary>
    /// Date after which no more occurrences should be created.
    /// </summary>
    public DateTime? EndDate { get; set; }

    /// <summary>
    /// Maximum number of occurrences to create.
    /// </summary>
    [Range(1, 1000)]
    public int? MaxOccurrences { get; set; }

    /// <summary>
    /// Number of occurrences created so far.
    /// </summary>
    public int OccurrenceCount { get; set; }

    /// <summary>
    /// Whether this pattern is active and should create new instances.
    /// </summary>
    [Required]
    public bool IsActive { get; set; } = true;

    #endregion

    #region Template Data (copied to new instances)

    /// <summary>
    /// Title for new task instances.
    /// </summary>
    [Required]
    [StringLength(500)]
    public string TemplateTitle { get; set; } = string.Empty;

    /// <summary>
    /// Description for new task instances.
    /// </summary>
    [StringLength(4000)]
    public string? TemplateDescription { get; set; }

    /// <summary>
    /// Context ID for new task instances.
    /// </summary>
    public Guid? TemplateContextId { get; set; }

    /// <summary>
    /// Context navigation property.
    /// </summary>
    [JsonIgnore]
    public Context? TemplateContext { get; set; }

    /// <summary>
    /// Project ID for new task instances.
    /// </summary>
    public Guid? TemplateProjectId { get; set; }

    /// <summary>
    /// Project navigation property.
    /// </summary>
    [JsonIgnore]
    public Project? TemplateProject { get; set; }

    /// <summary>
    /// Priority for new task instances.
    /// </summary>
    [Required]
    public Priority TemplatePriority { get; set; } = Priority.None;

    /// <summary>
    /// Energy level for new task instances.
    /// </summary>
    public EnergyLevel? TemplateEnergyLevel { get; set; }

    /// <summary>
    /// Estimated minutes for new task instances.
    /// </summary>
    [Range(1, 10080)]
    public int? TemplateEstimatedMinutes { get; set; }

    /// <summary>
    /// Whether new instances should be marked as next actions.
    /// </summary>
    public bool TemplateIsNextAction { get; set; }

    #endregion

    #region Current Instance Link

    /// <summary>
    /// Link to the current active ActionItem instance (if any).
    /// Updated when a new instance is created or current is completed.
    /// </summary>
    public Guid? CurrentActionItemId { get; set; }

    /// <summary>
    /// Navigation property to the current active instance.
    /// </summary>
    [JsonIgnore]
    public ActionItem? CurrentActionItem { get; set; }

    #endregion
}
