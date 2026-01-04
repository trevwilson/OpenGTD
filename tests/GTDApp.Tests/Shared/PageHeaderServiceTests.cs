using GTDApp.Shared;

namespace GTDApp.Tests.Shared;

/// <summary>
/// Unit tests for PageHeaderService.
/// </summary>
public class PageHeaderServiceTests
{
    [Test]
    public void InitialState_HasNullValues()
    {
        // Arrange
        var service = new PageHeaderService();

        // Assert
        service.Title.Should().BeNull();
        service.Subtitle.Should().BeNull();
    }

    [Test]
    public void SetHeader_SetsTitleAndSubtitle()
    {
        // Arrange
        var service = new PageHeaderService();

        // Act
        service.SetHeader("Test Title", "Test Subtitle");

        // Assert
        service.Title.Should().Be("Test Title");
        service.Subtitle.Should().Be("Test Subtitle");
    }

    [Test]
    public void SetHeader_WithOnlyTitle_SetsSubtitleToNull()
    {
        // Arrange
        var service = new PageHeaderService();

        // Act
        service.SetHeader("Test Title");

        // Assert
        service.Title.Should().Be("Test Title");
        service.Subtitle.Should().BeNull();
    }

    [Test]
    public void SetHeader_FiresOnChangeEvent()
    {
        // Arrange
        var service = new PageHeaderService();
        var eventFired = false;
        service.OnChange += () => eventFired = true;

        // Act
        service.SetHeader("Test Title");

        // Assert
        eventFired.Should().BeTrue();
    }

    [Test]
    public void SetHeader_WithNullTitle_ClearsTitle()
    {
        // Arrange
        var service = new PageHeaderService();
        service.SetHeader("Initial Title", "Initial Subtitle");

        // Act
        service.SetHeader(null, "New Subtitle");

        // Assert
        service.Title.Should().BeNull();
        service.Subtitle.Should().Be("New Subtitle");
    }

    [Test]
    public void Clear_ClearsTitleAndSubtitle()
    {
        // Arrange
        var service = new PageHeaderService();
        service.SetHeader("Test Title", "Test Subtitle");

        // Act
        service.Clear();

        // Assert
        service.Title.Should().BeNull();
        service.Subtitle.Should().BeNull();
    }

    [Test]
    public void Clear_FiresOnChangeEvent()
    {
        // Arrange
        var service = new PageHeaderService();
        service.SetHeader("Test Title");
        var eventFired = false;
        service.OnChange += () => eventFired = true;

        // Act
        service.Clear();

        // Assert
        eventFired.Should().BeTrue();
    }

    [Test]
    public void OnChange_WithNoSubscribers_DoesNotThrow()
    {
        // Arrange
        var service = new PageHeaderService();

        // Act & Assert - should not throw
        var act = () => service.SetHeader("Test");
        act.Should().NotThrow();
    }

    [Test]
    public void OnChange_WithMultipleSubscribers_FiresAll()
    {
        // Arrange
        var service = new PageHeaderService();
        var count = 0;
        service.OnChange += () => count++;
        service.OnChange += () => count++;
        service.OnChange += () => count++;

        // Act
        service.SetHeader("Test");

        // Assert
        count.Should().Be(3);
    }
}
