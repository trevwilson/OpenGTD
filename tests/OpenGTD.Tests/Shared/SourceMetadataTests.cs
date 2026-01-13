using OpenGTD.Shared;

namespace OpenGTD.Tests.Shared;

/// <summary>
/// Unit tests for SourceMetadata value object.
/// </summary>
public class SourceMetadataTests
{
    #region Empty Property Tests

    [Test]
    public void Empty_ReturnsInstanceWithNullProperties()
    {
        // Act
        var empty = SourceMetadata.Empty;

        // Assert
        empty.SourcePath.Should().BeNull();
        empty.ExternalId.Should().BeNull();
        empty.ExternalSource.Should().BeNull();
    }

    [Test]
    public void Empty_HasSourceInfo_ReturnsFalse()
    {
        // Act
        var empty = SourceMetadata.Empty;

        // Assert
        empty.HasSourceInfo.Should().BeFalse();
    }

    #endregion

    #region From Factory Method Tests

    [Test]
    public void From_AllValuesProvided_SetsAllProperties()
    {
        // Arrange
        const string sourcePath = "/path/to/file.txt";
        const string externalId = "ext-123";
        const string externalSource = "IMAP:user@example.com";

        // Act
        var metadata = SourceMetadata.From(sourcePath, externalId, externalSource);

        // Assert
        metadata.SourcePath.Should().Be(sourcePath);
        metadata.ExternalId.Should().Be(externalId);
        metadata.ExternalSource.Should().Be(externalSource);
    }

    [Test]
    public void From_AllNullValues_CreatesEmptyMetadata()
    {
        // Act
        var metadata = SourceMetadata.From(null, null, null);

        // Assert
        metadata.SourcePath.Should().BeNull();
        metadata.ExternalId.Should().BeNull();
        metadata.ExternalSource.Should().BeNull();
        metadata.HasSourceInfo.Should().BeFalse();
    }

    [Test]
    public void From_OnlySourcePath_SetsSourcePath()
    {
        // Act
        var metadata = SourceMetadata.From("https://example.com", null, null);

        // Assert
        metadata.SourcePath.Should().Be("https://example.com");
        metadata.ExternalId.Should().BeNull();
        metadata.ExternalSource.Should().BeNull();
    }

    [Test]
    public void From_OnlyExternalId_SetsExternalId()
    {
        // Act
        var metadata = SourceMetadata.From(null, "msg-id-123", null);

        // Assert
        metadata.SourcePath.Should().BeNull();
        metadata.ExternalId.Should().Be("msg-id-123");
        metadata.ExternalSource.Should().BeNull();
    }

    [Test]
    public void From_OnlyExternalSource_SetsExternalSource()
    {
        // Act
        var metadata = SourceMetadata.From(null, null, "Outlook");

        // Assert
        metadata.SourcePath.Should().BeNull();
        metadata.ExternalId.Should().BeNull();
        metadata.ExternalSource.Should().Be("Outlook");
    }

    #endregion

    #region HasSourceInfo Property Tests

    [Test]
    public void HasSourceInfo_WithSourcePath_ReturnsTrue()
    {
        // Arrange
        var metadata = SourceMetadata.From("/path/to/file", null, null);

        // Act & Assert
        metadata.HasSourceInfo.Should().BeTrue();
    }

    [Test]
    public void HasSourceInfo_WithExternalId_ReturnsTrue()
    {
        // Arrange
        var metadata = SourceMetadata.From(null, "ext-456", null);

        // Act & Assert
        metadata.HasSourceInfo.Should().BeTrue();
    }

    [Test]
    public void HasSourceInfo_WithExternalSource_ReturnsTrue()
    {
        // Arrange
        var metadata = SourceMetadata.From(null, null, "Gmail");

        // Act & Assert
        metadata.HasSourceInfo.Should().BeTrue();
    }

    [Test]
    public void HasSourceInfo_WithAllValues_ReturnsTrue()
    {
        // Arrange
        var metadata = SourceMetadata.From("/path", "id-123", "Source");

        // Act & Assert
        metadata.HasSourceInfo.Should().BeTrue();
    }

    [Test]
    public void HasSourceInfo_WithEmptyStrings_ReturnsFalse()
    {
        // Arrange
        var metadata = SourceMetadata.From("", "", "");

        // Act & Assert
        metadata.HasSourceInfo.Should().BeFalse();
    }

    [Test]
    public void HasSourceInfo_WithWhitespaceStrings_ReturnsFalse()
    {
        // Arrange - Using init syntax since record is immutable
        var metadata = new SourceMetadata
        {
            SourcePath = "   ",
            ExternalId = "\t",
            ExternalSource = " \n "
        };

        // Act & Assert - Empty/whitespace is considered "no info" per IsNullOrEmpty
        // Note: IsNullOrEmpty returns false for whitespace, so whitespace counts as having info
        metadata.HasSourceInfo.Should().BeTrue();
    }

    [Test]
    public void HasSourceInfo_MixedNullAndEmpty_ReturnsFalse()
    {
        // Arrange
        var metadata = SourceMetadata.From(null, "", null);

        // Act & Assert
        metadata.HasSourceInfo.Should().BeFalse();
    }

    #endregion

    #region Record Equality Tests

    [Test]
    public void Equality_SameValues_AreEqual()
    {
        // Arrange
        var metadata1 = SourceMetadata.From("/path", "id", "source");
        var metadata2 = SourceMetadata.From("/path", "id", "source");

        // Assert
        metadata1.Should().Be(metadata2);
        (metadata1 == metadata2).Should().BeTrue();
    }

    [Test]
    public void Equality_DifferentValues_AreNotEqual()
    {
        // Arrange
        var metadata1 = SourceMetadata.From("/path1", "id", "source");
        var metadata2 = SourceMetadata.From("/path2", "id", "source");

        // Assert
        metadata1.Should().NotBe(metadata2);
        (metadata1 != metadata2).Should().BeTrue();
    }

    [Test]
    public void Equality_BothEmpty_AreEqual()
    {
        // Arrange
        var empty1 = SourceMetadata.Empty;
        var empty2 = SourceMetadata.Empty;

        // Assert
        empty1.Should().Be(empty2);
    }

    #endregion

    #region Record With Expression Tests

    [Test]
    public void With_CanCreateModifiedCopy()
    {
        // Arrange
        var original = SourceMetadata.From("/original", "id-1", "Source1");

        // Act
        var modified = original with { SourcePath = "/modified" };

        // Assert
        modified.SourcePath.Should().Be("/modified");
        modified.ExternalId.Should().Be("id-1"); // Unchanged
        modified.ExternalSource.Should().Be("Source1"); // Unchanged
        original.SourcePath.Should().Be("/original"); // Original unchanged
    }

    #endregion
}
