using FluentValidation;

namespace OpenGTD.Features.Recurrence;

/// <summary>
/// Validates recurrence pattern DTOs for business rules.
/// </summary>
public class CreateRecurrencePatternDtoValidator : AbstractValidator<CreateRecurrencePatternDto>
{
    public CreateRecurrencePatternDtoValidator()
    {
        // Template title is required
        RuleFor(x => x.TemplateTitle)
            .NotEmpty().WithMessage("Title is required")
            .MaximumLength(500).WithMessage("Title cannot exceed 500 characters");

        RuleFor(x => x.TemplateDescription)
            .MaximumLength(4000).WithMessage("Description cannot exceed 4000 characters");

        // Fixed interval must be positive
        RuleFor(x => x.FixedInterval)
            .GreaterThan(0).WithMessage("Interval must be at least 1");

        // For fixed schedules, frequency is required
        When(x => x.Type == RecurrenceType.Fixed, () =>
        {
            RuleFor(x => x.Frequency)
                .NotNull().WithMessage("Frequency is required for fixed schedule recurrence");
        });

        // For relative schedules, interval value and unit are required
        When(x => x.Type == RecurrenceType.Relative, () =>
        {
            RuleFor(x => x.IntervalValue)
                .NotNull().WithMessage("Interval value is required for relative recurrence")
                .GreaterThan(0).WithMessage("Interval value must be positive");

            RuleFor(x => x.IntervalUnit)
                .NotNull().WithMessage("Interval unit is required for relative recurrence");
        });

        // Day of month validation
        When(x => x.DayOfMonth.HasValue, () =>
        {
            RuleFor(x => x.DayOfMonth)
                .InclusiveBetween(1, 31).WithMessage("Day of month must be between 1 and 31");
        });

        // Week of month validation
        When(x => x.WeekOfMonth.HasValue, () =>
        {
            RuleFor(x => x.WeekOfMonth)
                .InclusiveBetween(1, 5).WithMessage("Week of month must be between 1 and 5");
        });

        // Month of year validation
        When(x => x.MonthOfYear.HasValue, () =>
        {
            RuleFor(x => x.MonthOfYear)
                .InclusiveBetween(1, 12).WithMessage("Month must be between 1 and 12");
        });

        // Max occurrences validation
        When(x => x.MaxOccurrences.HasValue, () =>
        {
            RuleFor(x => x.MaxOccurrences)
                .GreaterThan(0).WithMessage("Max occurrences must be positive");
        });

        // Estimated minutes validation
        When(x => x.TemplateEstimatedMinutes.HasValue, () =>
        {
            RuleFor(x => x.TemplateEstimatedMinutes)
                .GreaterThan(0).WithMessage("Estimated minutes must be positive");
        });
    }
}

/// <summary>
/// Validates update recurrence pattern DTOs.
/// </summary>
public class UpdateRecurrencePatternDtoValidator : AbstractValidator<UpdateRecurrencePatternDto>
{
    public UpdateRecurrencePatternDtoValidator()
    {
        // Same rules as create
        RuleFor(x => x.TemplateTitle)
            .NotEmpty().WithMessage("Title is required")
            .MaximumLength(500).WithMessage("Title cannot exceed 500 characters");

        RuleFor(x => x.TemplateDescription)
            .MaximumLength(4000).WithMessage("Description cannot exceed 4000 characters");

        RuleFor(x => x.FixedInterval)
            .GreaterThan(0).WithMessage("Interval must be at least 1");

        When(x => x.Type == RecurrenceType.Fixed, () =>
        {
            RuleFor(x => x.Frequency)
                .NotNull().WithMessage("Frequency is required for fixed schedule recurrence");
        });

        When(x => x.Type == RecurrenceType.Relative, () =>
        {
            RuleFor(x => x.IntervalValue)
                .NotNull().WithMessage("Interval value is required for relative recurrence")
                .GreaterThan(0).WithMessage("Interval value must be positive");

            RuleFor(x => x.IntervalUnit)
                .NotNull().WithMessage("Interval unit is required for relative recurrence");
        });

        When(x => x.DayOfMonth.HasValue, () =>
        {
            RuleFor(x => x.DayOfMonth)
                .InclusiveBetween(1, 31).WithMessage("Day of month must be between 1 and 31");
        });

        When(x => x.WeekOfMonth.HasValue, () =>
        {
            RuleFor(x => x.WeekOfMonth)
                .InclusiveBetween(1, 5).WithMessage("Week of month must be between 1 and 5");
        });

        When(x => x.MonthOfYear.HasValue, () =>
        {
            RuleFor(x => x.MonthOfYear)
                .InclusiveBetween(1, 12).WithMessage("Month must be between 1 and 12");
        });

        When(x => x.MaxOccurrences.HasValue, () =>
        {
            RuleFor(x => x.MaxOccurrences)
                .GreaterThan(0).WithMessage("Max occurrences must be positive");
        });

        When(x => x.TemplateEstimatedMinutes.HasValue, () =>
        {
            RuleFor(x => x.TemplateEstimatedMinutes)
                .GreaterThan(0).WithMessage("Estimated minutes must be positive");
        });
    }
}
