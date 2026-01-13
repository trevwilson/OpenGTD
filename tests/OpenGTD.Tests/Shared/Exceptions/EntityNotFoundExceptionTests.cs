using OpenGTD.Shared.Exceptions;

namespace OpenGTD.Tests.Shared.Exceptions;

/// <summary>
/// Unit tests for EntityNotFoundException.
/// </summary>
public class EntityNotFoundExceptionTests
{
    [Test]
    public void Constructor_Default_CreatesExceptionWithNoMessage()
    {
        // Act
        var exception = new EntityNotFoundException();

        // Assert
        exception.Message.Should().NotBeNullOrEmpty(); // Default exception message
        exception.EntityName.Should().BeNull();
        exception.Key.Should().BeNull();
        exception.InnerException.Should().BeNull();
    }

    [Test]
    public void Constructor_WithMessage_SetsMessage()
    {
        // Arrange
        const string message = "Custom error message";

        // Act
        var exception = new EntityNotFoundException(message);

        // Assert
        exception.Message.Should().Be(message);
        exception.EntityName.Should().BeNull();
        exception.Key.Should().BeNull();
        exception.InnerException.Should().BeNull();
    }

    [Test]
    public void Constructor_WithMessageAndInnerException_SetsBoth()
    {
        // Arrange
        const string message = "Outer error";
        var innerException = new InvalidOperationException("Inner error");

        // Act
        var exception = new EntityNotFoundException(message, innerException);

        // Assert
        exception.Message.Should().Be(message);
        exception.InnerException.Should().BeSameAs(innerException);
        exception.EntityName.Should().BeNull();
        exception.Key.Should().BeNull();
    }

    [Test]
    public void Constructor_WithEntityNameAndKey_FormatsMessage()
    {
        // Arrange
        const string entityName = "ActionItem";
        const int key = 42;

        // Act
        var exception = new EntityNotFoundException(entityName, key);

        // Assert
        exception.Message.Should().Be("Entity 'ActionItem' with key '42' was not found.");
        exception.EntityName.Should().Be(entityName);
        exception.Key.Should().Be(key);
    }

    [Test]
    public void Constructor_WithEntityNameAndStringKey_FormatsMessage()
    {
        // Arrange
        const string entityName = "User";
        const string key = "user-guid-123";

        // Act
        var exception = new EntityNotFoundException(entityName, key);

        // Assert
        exception.Message.Should().Be("Entity 'User' with key 'user-guid-123' was not found.");
        exception.EntityName.Should().Be(entityName);
        exception.Key.Should().Be(key);
    }

    [Test]
    public void EntityName_Property_IsAccessible()
    {
        // Arrange
        var exception = new EntityNotFoundException("Project", 99);

        // Act
        var entityName = exception.EntityName;

        // Assert
        entityName.Should().Be("Project");
    }

    [Test]
    public void Key_Property_IsAccessible()
    {
        // Arrange
        var exception = new EntityNotFoundException("Context", 55);

        // Act
        var key = exception.Key;

        // Assert
        key.Should().Be(55);
    }

    [Test]
    public void Exception_CanBeThrown_AndCaught()
    {
        // Arrange & Act & Assert
        Action act = () => throw new EntityNotFoundException("Test", 1);

        act.Should().Throw<EntityNotFoundException>()
            .WithMessage("*Test*")
            .WithMessage("*1*");
    }

    [Test]
    public void Exception_InheritsFromException()
    {
        // Arrange
        var exception = new EntityNotFoundException();

        // Assert
        exception.Should().BeAssignableTo<Exception>();
    }
}
