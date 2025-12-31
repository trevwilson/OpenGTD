using System.Text;
using GTDApp.Features.Attachments;
using Microsoft.Extensions.Logging;
using Moq;

namespace GTDApp.Tests.Features.Attachments;

/// <summary>
/// Unit tests for LocalFileStorageService.
/// Uses a temporary directory for each test that is cleaned up after.
/// </summary>
public class LocalFileStorageServiceTests : IDisposable
{
    private readonly string _testBasePath;
    private readonly Mock<ILogger<LocalFileStorageService>> _loggerMock;
    private readonly LocalFileStorageService _service;

    public LocalFileStorageServiceTests()
    {
        // Create a unique temporary directory for each test
        _testBasePath = Path.Combine(Path.GetTempPath(), "GTDApp_Tests", Guid.NewGuid().ToString());
        _loggerMock = new Mock<ILogger<LocalFileStorageService>>();
        _service = new LocalFileStorageService(_loggerMock.Object, _testBasePath);
    }

    #region SaveFileAsync Tests

    [Test]
    public async Task SaveFileAsync_SavesFileAndReturnsRelativePath()
    {
        // Arrange
        var content = "Hello, World!";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(content));

        // Act
        var storagePath = await _service.SaveFileAsync(stream, "test.txt", "text/plain");

        // Assert
        storagePath.Should().NotBeNullOrEmpty();
        storagePath.Should().EndWith("_test.txt");
        storagePath.Should().MatchRegex(@"^\d{4}[\\/]\d{2}[\\/][a-f0-9]{8}_test\.txt$");

        // Verify file was actually written
        var fullPath = Path.Combine(_testBasePath, storagePath);
        File.Exists(fullPath).Should().BeTrue();

        var savedContent = await File.ReadAllTextAsync(fullPath);
        savedContent.Should().Be("Hello, World!");
    }

    [Test]
    public async Task SaveFileAsync_CreatesYearMonthDirectoryStructure()
    {
        // Arrange
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("test content"));

        // Act
        var storagePath = await _service.SaveFileAsync(stream, "document.pdf", "application/pdf");

        // Assert
        var now = DateTime.UtcNow;
        var expectedPathStart = Path.Combine(now.Year.ToString(), now.Month.ToString("D2"));
        storagePath.Should().StartWith(expectedPathStart);
    }

    [Test]
    public async Task SaveFileAsync_HandlesLargeFiles()
    {
        // Arrange - create a 1MB file
        var largeContent = new byte[1024 * 1024];
        new Random().NextBytes(largeContent);
        using var stream = new MemoryStream(largeContent);

        // Act
        var storagePath = await _service.SaveFileAsync(stream, "large-file.bin", "application/octet-stream");

        // Assert
        var fullPath = Path.Combine(_testBasePath, storagePath);
        File.Exists(fullPath).Should().BeTrue();

        var fileInfo = new FileInfo(fullPath);
        fileInfo.Length.Should().Be(1024 * 1024);
    }

    [Test]
    public async Task SaveFileAsync_SanitizesFileName()
    {
        // Arrange
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("test"));

        // Act
        var storagePath = await _service.SaveFileAsync(stream, "my<file>name:with|invalid*chars?.txt", "text/plain");

        // Assert
        storagePath.Should().NotContain("<");
        storagePath.Should().NotContain(">");
        storagePath.Should().NotContain(":");
        storagePath.Should().NotContain("|");
        storagePath.Should().NotContain("*");
        storagePath.Should().NotContain("?");

        var fullPath = Path.Combine(_testBasePath, storagePath);
        File.Exists(fullPath).Should().BeTrue();
    }

    [Test]
    public async Task SaveFileAsync_TruncatesLongFileNames()
    {
        // Arrange
        var longName = new string('a', 200) + ".txt";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("test"));

        // Act
        var storagePath = await _service.SaveFileAsync(stream, longName, "text/plain");

        // Assert
        var fileName = Path.GetFileName(storagePath);
        // Account for the 8-char guid prefix and underscore
        fileName.Length.Should().BeLessThanOrEqualTo(109); // 8 (guid) + 1 (_) + 100 (max name)

        var fullPath = Path.Combine(_testBasePath, storagePath);
        File.Exists(fullPath).Should().BeTrue();
    }

    [Test]
    public async Task SaveFileAsync_GeneratesUniquePathsForSameFileName()
    {
        // Arrange
        using var stream1 = new MemoryStream(Encoding.UTF8.GetBytes("content 1"));
        using var stream2 = new MemoryStream(Encoding.UTF8.GetBytes("content 2"));

        // Act
        var path1 = await _service.SaveFileAsync(stream1, "duplicate.txt", "text/plain");
        var path2 = await _service.SaveFileAsync(stream2, "duplicate.txt", "text/plain");

        // Assert
        path1.Should().NotBe(path2);

        var fullPath1 = Path.Combine(_testBasePath, path1);
        var fullPath2 = Path.Combine(_testBasePath, path2);

        File.Exists(fullPath1).Should().BeTrue();
        File.Exists(fullPath2).Should().BeTrue();

        (await File.ReadAllTextAsync(fullPath1)).Should().Be("content 1");
        (await File.ReadAllTextAsync(fullPath2)).Should().Be("content 2");
    }

    [Test]
    public async Task SaveFileAsync_LogsInformation()
    {
        // Arrange
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("test"));

        // Act
        await _service.SaveFileAsync(stream, "logged.txt", "text/plain");

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Saved file")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region GetFileAsync Tests

    [Test]
    public async Task GetFileAsync_ReturnsStreamWhenFileExists()
    {
        // Arrange
        var content = "Stored content";
        using var saveStream = new MemoryStream(Encoding.UTF8.GetBytes(content));
        var storagePath = await _service.SaveFileAsync(saveStream, "retrieve-me.txt", "text/plain");

        // Act
        using var retrievedStream = await _service.GetFileAsync(storagePath);

        // Assert
        retrievedStream.Should().NotBeNull();
        using var reader = new StreamReader(retrievedStream!);
        var retrievedContent = await reader.ReadToEndAsync();
        retrievedContent.Should().Be("Stored content");
    }

    [Test]
    public async Task GetFileAsync_ReturnsNullWhenFileNotFound()
    {
        // Act
        var result = await _service.GetFileAsync("nonexistent/path/file.txt");

        // Assert
        result.Should().BeNull();
    }

    [Test]
    public async Task GetFileAsync_LogsWarningWhenFileNotFound()
    {
        // Act
        await _service.GetFileAsync("missing/file.txt");

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("File not found")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region DeleteFileAsync Tests

    [Test]
    public async Task DeleteFileAsync_DeletesFileAndReturnsTrue()
    {
        // Arrange
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("to delete"));
        var storagePath = await _service.SaveFileAsync(stream, "delete-me.txt", "text/plain");
        var fullPath = Path.Combine(_testBasePath, storagePath);
        File.Exists(fullPath).Should().BeTrue();

        // Act
        var result = await _service.DeleteFileAsync(storagePath);

        // Assert
        result.Should().BeTrue();
        File.Exists(fullPath).Should().BeFalse();
    }

    [Test]
    public async Task DeleteFileAsync_ReturnsFalseWhenFileNotFound()
    {
        // Act
        var result = await _service.DeleteFileAsync("nonexistent/file.txt");

        // Assert
        result.Should().BeFalse();
    }

    [Test]
    public async Task DeleteFileAsync_CleansUpEmptyDirectories()
    {
        // Arrange
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("test"));
        var storagePath = await _service.SaveFileAsync(stream, "cleanup-test.txt", "text/plain");
        var fullPath = Path.Combine(_testBasePath, storagePath);
        var directory = Path.GetDirectoryName(fullPath)!;
        Directory.Exists(directory).Should().BeTrue();

        // Act
        await _service.DeleteFileAsync(storagePath);

        // Assert - the year/month directories should be cleaned up if empty
        Directory.Exists(directory).Should().BeFalse();
    }

    [Test]
    public async Task DeleteFileAsync_DoesNotDeleteNonEmptyDirectories()
    {
        // Arrange - save two files
        using var stream1 = new MemoryStream(Encoding.UTF8.GetBytes("file 1"));
        using var stream2 = new MemoryStream(Encoding.UTF8.GetBytes("file 2"));

        var path1 = await _service.SaveFileAsync(stream1, "keep.txt", "text/plain");
        var path2 = await _service.SaveFileAsync(stream2, "delete.txt", "text/plain");

        var directory = Path.GetDirectoryName(Path.Combine(_testBasePath, path1))!;

        // Act
        await _service.DeleteFileAsync(path2);

        // Assert - directory should still exist because file 1 is there
        Directory.Exists(directory).Should().BeTrue();
    }

    [Test]
    public async Task DeleteFileAsync_LogsInformationOnSuccess()
    {
        // Arrange
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("test"));
        var storagePath = await _service.SaveFileAsync(stream, "log-test.txt", "text/plain");

        // Act
        await _service.DeleteFileAsync(storagePath);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Deleted file")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region ExistsAsync Tests

    [Test]
    public async Task ExistsAsync_ReturnsTrueWhenFileExists()
    {
        // Arrange
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("test"));
        var storagePath = await _service.SaveFileAsync(stream, "exists.txt", "text/plain");

        // Act
        var result = await _service.ExistsAsync(storagePath);

        // Assert
        result.Should().BeTrue();
    }

    [Test]
    public async Task ExistsAsync_ReturnsFalseWhenFileNotFound()
    {
        // Act
        var result = await _service.ExistsAsync("nonexistent/file.txt");

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region GetFullPath Tests

    [Test]
    public void GetFullPath_ReturnsCorrectPath()
    {
        // Arrange
        var storagePath = "2024/12/abc123_test.txt";

        // Act
        var fullPath = _service.GetFullPath(storagePath);

        // Assert
        fullPath.Should().Be(Path.Combine(_testBasePath, storagePath));
    }

    [Test]
    public async Task GetFullPath_MatchesSavedFilePath()
    {
        // Arrange
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("test"));
        var storagePath = await _service.SaveFileAsync(stream, "fullpath-test.txt", "text/plain");

        // Act
        var fullPath = _service.GetFullPath(storagePath);

        // Assert
        File.Exists(fullPath).Should().BeTrue();
    }

    #endregion

    public void Dispose()
    {
        // Clean up the test directory
        if (Directory.Exists(_testBasePath))
        {
            try
            {
                Directory.Delete(_testBasePath, recursive: true);
            }
            catch
            {
                // Ignore cleanup errors in tests
            }
        }
    }
}
