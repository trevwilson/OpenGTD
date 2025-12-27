using FluentValidation;

namespace GTDApp.Features.Actions;

/// <summary>
/// Validates ActionItemDto for business rules and data constraints.
/// </summary>
public class ActionItemDtoValidator : AbstractValidator<ActionItemDto>
{
    public ActionItemDtoValidator()
    {
        // Required fields
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required")
            .MaximumLength(500).WithMessage("Title cannot exceed 500 characters");

        // Optional field constraints
        RuleFor(x => x.Description)
            .MaximumLength(4000).WithMessage("Description cannot exceed 4000 characters");

        // Date relationship rules: StartDate <= DueDate <= Deadline
        When(x => x.StartDate.HasValue && x.DueDate.HasValue, () =>
        {
            RuleFor(x => x.StartDate)
                .LessThanOrEqualTo(x => x.DueDate)
                .WithMessage("Start date must be on or before due date");
        });

        When(x => x.StartDate.HasValue && x.Deadline.HasValue, () =>
        {
            RuleFor(x => x.StartDate)
                .LessThanOrEqualTo(x => x.Deadline)
                .WithMessage("Start date must be on or before deadline");
        });

        When(x => x.DueDate.HasValue && x.Deadline.HasValue, () =>
        {
            RuleFor(x => x.DueDate)
                .LessThanOrEqualTo(x => x.Deadline)
                .WithMessage("Due date must be on or before deadline");
        });

        // EstimatedMinutes should be positive if provided
        When(x => x.EstimatedMinutes.HasValue, () =>
        {
            RuleFor(x => x.EstimatedMinutes)
                .GreaterThan(0).WithMessage("Estimated minutes must be positive");
        });
    }
}
