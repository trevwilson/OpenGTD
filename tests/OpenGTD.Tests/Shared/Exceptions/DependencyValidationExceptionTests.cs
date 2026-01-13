using OpenGTD.Shared.Exceptions;

namespace OpenGTD.Tests.Shared.Exceptions;

/// <summary>
/// Unit tests for DependencyValidationException.
/// </summary>
public class DependencyValidationExceptionTests
{
    [Test]
    public void Constructor_WithMessage_SetsMessage()
    {
        // Arrange
        const string message = "Cannot create circular dependency";

        // Act
        var exception = new DependencyValidationException(message);

        // Assert
        exception.Message.Should().Be(message);
        exception.InnerException.Should().BeNull();
    }

    [Test]
    public void Constructor_WithMessageAndInnerException_SetsBoth()
    {
        // Arrange
        const string message = "Dependency validation failed";
        var innerException = new InvalidOperationException("Inner cause");

        // Act
        var exception = new DependencyValidationException(message, innerException);

        // Assert
        exception.Message.Should().Be(message);
        exception.InnerException.Should().BeSameAs(innerException);
    }

    [Test]
    public void Exception_CanBeThrown_AndCaught()
    {
        // Arrange & Act & Assert
        Action act = () => throw new DependencyValidationException("Self-dependency not allowed");

        act.Should().Throw<DependencyValidationException>()
            .WithMessage("Self-dependency not allowed");
    }

    [Test]
    public void Exception_InheritsFromException()
    {
        // Arrange
        var exception = new DependencyValidationException("Test");

        // Assert
        exception.Should().BeAssignableTo<Exception>();
    }

    [Test]
    public void Exception_WithInnerException_PreservesStackTrace()
    {
        // Arrange
        Exception innerException;
        try
        {
            throw new InvalidOperationException("Root cause");
        }
        catch (Exception ex)
        {
            innerException = ex;
        }

        // Act
        var exception = new DependencyValidationException("Outer error", innerException);

        // Assert
        exception.InnerException.Should().NotBeNull();
        exception.InnerException!.Message.Should().Be("Root cause");
        exception.InnerException.StackTrace.Should().NotBeNullOrEmpty();
    }
}
