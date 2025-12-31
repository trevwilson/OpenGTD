using FluentAssertions;
using FluentValidation.Results;
using GTDApp.Shared.Validation;

namespace GTDApp.Tests.Shared;

/// <summary>
/// Unit tests for ValidationErrorHelper.
/// </summary>
public class ValidationErrorHelperTests
{
    [Test]
    public void ToFieldErrors_GroupsByPropertyName()
    {
        // Arrange
        var failures = new List<ValidationFailure>
        {
            new("Title", "Title is required"),
            new("Description", "Description is too long"),
            new("Title", "Title cannot exceed 500 characters")
        };

        // Act
        var result = ValidationErrorHelper.ToFieldErrors(failures);

        // Assert
        result.Should().HaveCount(2);
        result["Title"].Should().BeEquivalentTo(new[]
        {
            "Title is required",
            "Title cannot exceed 500 characters"
        });
        result["Description"].Should().BeEquivalentTo(new[] { "Description is too long" });
    }

    [Test]
    public void ToFieldErrors_HandlesEmptyPropertyName_AsGeneralErrors()
    {
        // Arrange
        var failures = new List<ValidationFailure>
        {
            new("", "General validation error"),
            new("Title", "Title is required")
        };

        // Act
        var result = ValidationErrorHelper.ToFieldErrors(failures);

        // Assert
        result.Should().HaveCount(2);
        result[""].Should().BeEquivalentTo(new[] { "General validation error" });
        result["Title"].Should().BeEquivalentTo(new[] { "Title is required" });
    }

    [Test]
    public void ToFieldErrors_HandlesNullPropertyName_AsEmptyKey()
    {
        // Arrange
        var failure = new ValidationFailure { ErrorMessage = "Null property error" };
        // PropertyName defaults to null when not set via constructor
        var failures = new List<ValidationFailure> { failure };

        // Act
        var result = ValidationErrorHelper.ToFieldErrors(failures);

        // Assert
        result.Should().HaveCount(1);
        result[""].Should().BeEquivalentTo(new[] { "Null property error" });
    }

    [Test]
    public void ToFieldErrors_WithEmptyList_ReturnsEmptyDictionary()
    {
        // Arrange
        var failures = new List<ValidationFailure>();

        // Act
        var result = ValidationErrorHelper.ToFieldErrors(failures);

        // Assert
        result.Should().BeEmpty();
    }

    [Test]
    public void ToFieldErrors_PreservesErrorMessageOrder()
    {
        // Arrange - errors added in specific order
        var failures = new List<ValidationFailure>
        {
            new("Title", "First error"),
            new("Title", "Second error"),
            new("Title", "Third error")
        };

        // Act
        var result = ValidationErrorHelper.ToFieldErrors(failures);

        // Assert - order should be preserved
        result["Title"].Should().ContainInOrder("First error", "Second error", "Third error");
    }
}
