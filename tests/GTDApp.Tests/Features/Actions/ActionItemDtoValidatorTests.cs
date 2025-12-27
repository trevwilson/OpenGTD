using FluentValidation.TestHelper;
using GTDApp.Features.Actions;

namespace GTDApp.Tests.Features.Actions;

/// <summary>
/// Unit tests for ActionItemDtoValidator.
/// </summary>
public class ActionItemDtoValidatorTests
{
    private readonly ActionItemDtoValidator _validator = new();

    #region Title Validation

    [Fact]
    public void Title_WhenEmpty_ShouldHaveValidationError()
    {
        var dto = new ActionItemDto { Title = "" };
        var result = _validator.TestValidate(dto);
        result.ShouldHaveValidationErrorFor(x => x.Title)
            .WithErrorMessage("Title is required");
    }

    [Fact]
    public void Title_WhenNull_ShouldHaveValidationError()
    {
        var dto = new ActionItemDto { Title = null! };
        var result = _validator.TestValidate(dto);
        result.ShouldHaveValidationErrorFor(x => x.Title);
    }

    [Fact]
    public void Title_WhenTooLong_ShouldHaveValidationError()
    {
        var dto = new ActionItemDto { Title = new string('a', 501) };
        var result = _validator.TestValidate(dto);
        result.ShouldHaveValidationErrorFor(x => x.Title)
            .WithErrorMessage("Title cannot exceed 500 characters");
    }

    [Fact]
    public void Title_WhenValid_ShouldNotHaveValidationError()
    {
        var dto = new ActionItemDto { Title = "Valid Title" };
        var result = _validator.TestValidate(dto);
        result.ShouldNotHaveValidationErrorFor(x => x.Title);
    }

    [Fact]
    public void Title_WhenAtMaxLength_ShouldNotHaveValidationError()
    {
        var dto = new ActionItemDto { Title = new string('a', 500) };
        var result = _validator.TestValidate(dto);
        result.ShouldNotHaveValidationErrorFor(x => x.Title);
    }

    #endregion

    #region Description Validation

    [Fact]
    public void Description_WhenTooLong_ShouldHaveValidationError()
    {
        var dto = new ActionItemDto { Title = "Valid", Description = new string('a', 4001) };
        var result = _validator.TestValidate(dto);
        result.ShouldHaveValidationErrorFor(x => x.Description)
            .WithErrorMessage("Description cannot exceed 4000 characters");
    }

    [Fact]
    public void Description_WhenNull_ShouldNotHaveValidationError()
    {
        var dto = new ActionItemDto { Title = "Valid", Description = null };
        var result = _validator.TestValidate(dto);
        result.ShouldNotHaveValidationErrorFor(x => x.Description);
    }

    [Fact]
    public void Description_WhenAtMaxLength_ShouldNotHaveValidationError()
    {
        var dto = new ActionItemDto { Title = "Valid", Description = new string('a', 4000) };
        var result = _validator.TestValidate(dto);
        result.ShouldNotHaveValidationErrorFor(x => x.Description);
    }

    #endregion

    #region Date Relationship Validation

    [Fact]
    public void StartDate_WhenAfterDueDate_ShouldHaveValidationError()
    {
        var dto = new ActionItemDto
        {
            Title = "Valid",
            StartDate = new DateTime(2025, 1, 15),
            DueDate = new DateTime(2025, 1, 10)
        };
        var result = _validator.TestValidate(dto);
        result.ShouldHaveValidationErrorFor(x => x.StartDate)
            .WithErrorMessage("Start date must be on or before due date");
    }

    [Fact]
    public void StartDate_WhenAfterDeadline_ShouldHaveValidationError()
    {
        var dto = new ActionItemDto
        {
            Title = "Valid",
            StartDate = new DateTime(2025, 1, 15),
            Deadline = new DateTime(2025, 1, 10)
        };
        var result = _validator.TestValidate(dto);
        result.ShouldHaveValidationErrorFor(x => x.StartDate)
            .WithErrorMessage("Start date must be on or before deadline");
    }

    [Fact]
    public void DueDate_WhenAfterDeadline_ShouldHaveValidationError()
    {
        var dto = new ActionItemDto
        {
            Title = "Valid",
            DueDate = new DateTime(2025, 1, 15),
            Deadline = new DateTime(2025, 1, 10)
        };
        var result = _validator.TestValidate(dto);
        result.ShouldHaveValidationErrorFor(x => x.DueDate)
            .WithErrorMessage("Due date must be on or before deadline");
    }

    [Fact]
    public void Dates_WhenAllInOrder_ShouldNotHaveValidationError()
    {
        var dto = new ActionItemDto
        {
            Title = "Valid",
            StartDate = new DateTime(2025, 1, 1),
            DueDate = new DateTime(2025, 1, 15),
            Deadline = new DateTime(2025, 1, 31)
        };
        var result = _validator.TestValidate(dto);
        result.ShouldNotHaveValidationErrorFor(x => x.StartDate);
        result.ShouldNotHaveValidationErrorFor(x => x.DueDate);
    }

    [Fact]
    public void Dates_WhenEqual_ShouldNotHaveValidationError()
    {
        var sameDate = new DateTime(2025, 1, 15);
        var dto = new ActionItemDto
        {
            Title = "Valid",
            StartDate = sameDate,
            DueDate = sameDate,
            Deadline = sameDate
        };
        var result = _validator.TestValidate(dto);
        result.ShouldNotHaveValidationErrorFor(x => x.StartDate);
        result.ShouldNotHaveValidationErrorFor(x => x.DueDate);
    }

    [Fact]
    public void Dates_WhenOnlyStartDateSet_ShouldNotHaveValidationError()
    {
        var dto = new ActionItemDto
        {
            Title = "Valid",
            StartDate = new DateTime(2025, 1, 15)
        };
        var result = _validator.TestValidate(dto);
        result.ShouldNotHaveValidationErrorFor(x => x.StartDate);
    }

    [Fact]
    public void Dates_WhenOnlyDeadlineSet_ShouldNotHaveValidationError()
    {
        var dto = new ActionItemDto
        {
            Title = "Valid",
            Deadline = new DateTime(2025, 1, 15)
        };
        var result = _validator.TestValidate(dto);
        result.ShouldNotHaveAnyValidationErrors();
    }

    #endregion

    #region EstimatedMinutes Validation

    [Fact]
    public void EstimatedMinutes_WhenZero_ShouldHaveValidationError()
    {
        var dto = new ActionItemDto { Title = "Valid", EstimatedMinutes = 0 };
        var result = _validator.TestValidate(dto);
        result.ShouldHaveValidationErrorFor(x => x.EstimatedMinutes)
            .WithErrorMessage("Estimated minutes must be positive");
    }

    [Fact]
    public void EstimatedMinutes_WhenNegative_ShouldHaveValidationError()
    {
        var dto = new ActionItemDto { Title = "Valid", EstimatedMinutes = -5 };
        var result = _validator.TestValidate(dto);
        result.ShouldHaveValidationErrorFor(x => x.EstimatedMinutes)
            .WithErrorMessage("Estimated minutes must be positive");
    }

    [Fact]
    public void EstimatedMinutes_WhenPositive_ShouldNotHaveValidationError()
    {
        var dto = new ActionItemDto { Title = "Valid", EstimatedMinutes = 30 };
        var result = _validator.TestValidate(dto);
        result.ShouldNotHaveValidationErrorFor(x => x.EstimatedMinutes);
    }

    [Fact]
    public void EstimatedMinutes_WhenNull_ShouldNotHaveValidationError()
    {
        var dto = new ActionItemDto { Title = "Valid", EstimatedMinutes = null };
        var result = _validator.TestValidate(dto);
        result.ShouldNotHaveValidationErrorFor(x => x.EstimatedMinutes);
    }

    #endregion

    #region Valid DTO Tests

    [Fact]
    public void ValidDto_ShouldPassValidation()
    {
        var dto = new ActionItemDto
        {
            Title = "Buy groceries",
            Description = "Get milk, bread, eggs",
            StartDate = new DateTime(2025, 1, 1),
            DueDate = new DateTime(2025, 1, 7),
            Deadline = new DateTime(2025, 1, 10),
            EstimatedMinutes = 30
        };

        var result = _validator.TestValidate(dto);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void MinimalValidDto_ShouldPassValidation()
    {
        var dto = new ActionItemDto { Title = "Simple task" };

        var result = _validator.TestValidate(dto);
        result.ShouldNotHaveAnyValidationErrors();
    }

    #endregion
}
