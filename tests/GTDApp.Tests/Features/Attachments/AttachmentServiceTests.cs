using GTDApp.Features.Attachments;
using GTDApp.Shared.Persistence;
using GTDApp.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace GTDApp.Tests.Features.Attachments;

/// <summary>
/// Unit tests for AttachmentService.
/// </summary>
public class AttachmentServiceTests : IDisposable
{
    private readonly string _databaseName;
    private readonly GTDDbContext _context;
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly Mock<IFileStorageService> _fileStorageServiceMock;
    private readonly Mock<ILogger<AttachmentService>> _loggerMock;
    private readonly AttachmentService _service;

    public AttachmentServiceTests()
    {
        _databaseName = Guid.NewGuid().ToString();
        _context = TestDbContextFactory.CreateInMemoryContext(_databaseName);
        _contextFactory = TestDbContextFactory.CreateFactory(_context, _databaseName);
        _fileStorageServiceMock = new Mock<IFileStorageService>();
        _loggerMock = new Mock<ILogger<AttachmentService>>();
        _service = new AttachmentService(_contextFactory, _fileStorageServiceMock.Object, _loggerMock.Object);
    }

    #region CreateAsync Tests

    [Fact]
    public async Task CreateAsync_ValidDto_CreatesAttachment()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem(1, "Test Inbox Item");
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateCreateAttachmentDto(
            fileName: "document.pdf",
            filePath: "2024/12/abc123_document.pdf",
            mimeType: "application/pdf",
            fileSize: 2048,
            inboxItemId: 1);

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();
        result.FileName.Should().Be("document.pdf");
        result.FilePath.Should().Be("2024/12/abc123_document.pdf");
        result.MimeType.Should().Be("application/pdf");
        result.FileSize.Should().Be(2048);

        // Verify in database
        using var assertContext = _contextFactory.CreateDbContext();
        var savedAttachment = await assertContext.Attachments.FindAsync(result.Id);
        savedAttachment.Should().NotBeNull();
        savedAttachment!.InboxItemId.Should().Be(1);
    }

    [Fact]
    public async Task CreateAsync_WithActionItemId_CreatesAttachmentForAction()
    {
        // Arrange
        var actionItem = TestDataBuilder.CreateActionItem(1, "Test Action");
        _context.ActionItems.Add(actionItem);
        await _context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateCreateAttachmentDto(
            fileName: "notes.txt",
            actionItemId: 1);

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();

        using var assertContext = _contextFactory.CreateDbContext();
        var savedAttachment = await assertContext.Attachments.FindAsync(result.Id);
        savedAttachment.Should().NotBeNull();
        savedAttachment!.ActionItemId.Should().Be(1);
        savedAttachment.InboxItemId.Should().BeNull();
        savedAttachment.ProjectId.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_WithProjectId_CreatesAttachmentForProject()
    {
        // Arrange
        var project = TestDataBuilder.CreateProject(1, "Test Project");
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateCreateAttachmentDto(
            fileName: "spec.docx",
            projectId: 1);

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();

        using var assertContext = _contextFactory.CreateDbContext();
        var savedAttachment = await assertContext.Attachments.FindAsync(result.Id);
        savedAttachment.Should().NotBeNull();
        savedAttachment!.ProjectId.Should().Be(1);
        savedAttachment.InboxItemId.Should().BeNull();
        savedAttachment.ActionItemId.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_LogsInformation()
    {
        // Arrange
        var dto = TestDataBuilder.CreateCreateAttachmentDto(fileName: "test.txt");

        // Act
        await _service.CreateAsync(dto);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Creating attachment")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region GetByInboxItemIdAsync Tests

    [Fact]
    public async Task GetByInboxItemIdAsync_ReturnsAttachmentsForInboxItem()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem(1, "Test Item");
        _context.InboxItems.Add(inboxItem);

        var attachment1 = TestDataBuilder.CreateAttachment(1, "file1.txt", inboxItemId: 1);
        var attachment2 = TestDataBuilder.CreateAttachment(2, "file2.txt", inboxItemId: 1);
        var otherAttachment = TestDataBuilder.CreateAttachment(3, "other.txt", inboxItemId: 2);

        _context.Attachments.AddRange(attachment1, attachment2, otherAttachment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByInboxItemIdAsync(1);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(a => a.FileName == "file1.txt");
        result.Should().Contain(a => a.FileName == "file2.txt");
        result.Should().NotContain(a => a.FileName == "other.txt");
    }

    [Fact]
    public async Task GetByInboxItemIdAsync_ReturnsEmptyListWhenNoAttachments()
    {
        // Act
        var result = await _service.GetByInboxItemIdAsync(999);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetByInboxItemIdAsync_ReturnsAttachmentsOrderedByCreatedAt()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem(1, "Test Item");
        _context.InboxItems.Add(inboxItem);

        var attachment1 = TestDataBuilder.CreateAttachment(1, "first.txt", inboxItemId: 1);
        attachment1.CreatedAt = DateTime.UtcNow.AddHours(-2);

        var attachment2 = TestDataBuilder.CreateAttachment(2, "second.txt", inboxItemId: 1);
        attachment2.CreatedAt = DateTime.UtcNow.AddHours(-1);

        var attachment3 = TestDataBuilder.CreateAttachment(3, "third.txt", inboxItemId: 1);
        attachment3.CreatedAt = DateTime.UtcNow;

        _context.Attachments.AddRange(attachment1, attachment2, attachment3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByInboxItemIdAsync(1);

        // Assert
        result.Should().HaveCount(3);
        result[0].FileName.Should().Be("first.txt");
        result[1].FileName.Should().Be("second.txt");
        result[2].FileName.Should().Be("third.txt");
    }

    #endregion

    #region GetByActionItemIdAsync Tests

    [Fact]
    public async Task GetByActionItemIdAsync_ReturnsAttachmentsForActionItem()
    {
        // Arrange
        var actionItem = TestDataBuilder.CreateActionItem(1, "Test Action");
        _context.ActionItems.Add(actionItem);

        var attachment1 = TestDataBuilder.CreateAttachment(1, "action-file1.txt", actionItemId: 1);
        var attachment2 = TestDataBuilder.CreateAttachment(2, "action-file2.txt", actionItemId: 1);

        _context.Attachments.AddRange(attachment1, attachment2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByActionItemIdAsync(1);

        // Assert
        result.Should().HaveCount(2);
        result.Should().OnlyContain(a => a.FileName.StartsWith("action-file"));
    }

    [Fact]
    public async Task GetByActionItemIdAsync_ReturnsEmptyListWhenNoAttachments()
    {
        // Act
        var result = await _service.GetByActionItemIdAsync(999);

        // Assert
        result.Should().BeEmpty();
    }

    #endregion

    #region GetByProjectIdAsync Tests

    [Fact]
    public async Task GetByProjectIdAsync_ReturnsAttachmentsForProject()
    {
        // Arrange
        var project = TestDataBuilder.CreateProject(1, "Test Project");
        _context.Projects.Add(project);

        var attachment1 = TestDataBuilder.CreateAttachment(1, "project-file1.txt", projectId: 1);
        var attachment2 = TestDataBuilder.CreateAttachment(2, "project-file2.txt", projectId: 1);

        _context.Attachments.AddRange(attachment1, attachment2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByProjectIdAsync(1);

        // Assert
        result.Should().HaveCount(2);
        result.Should().OnlyContain(a => a.FileName.StartsWith("project-file"));
    }

    [Fact]
    public async Task GetByProjectIdAsync_ReturnsEmptyListWhenNoAttachments()
    {
        // Act
        var result = await _service.GetByProjectIdAsync(999);

        // Assert
        result.Should().BeEmpty();
    }

    #endregion

    #region DeleteAsync Tests

    [Fact]
    public async Task DeleteAsync_DeletesAttachmentAndFile()
    {
        // Arrange
        var attachment = TestDataBuilder.CreateAttachment(1, "to-delete.txt", filePath: "2024/12/xyz_to-delete.txt");
        _context.Attachments.Add(attachment);
        await _context.SaveChangesAsync();

        _fileStorageServiceMock
            .Setup(x => x.DeleteFileAsync("2024/12/xyz_to-delete.txt"))
            .ReturnsAsync(true);

        // Act
        await _service.DeleteAsync(1);

        // Assert
        using var assertContext = _contextFactory.CreateDbContext();
        var deletedAttachment = await assertContext.Attachments.FindAsync(1);
        deletedAttachment.Should().BeNull();

        _fileStorageServiceMock.Verify(
            x => x.DeleteFileAsync("2024/12/xyz_to-delete.txt"),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_DoesNotThrowWhenAttachmentNotFound()
    {
        // Act
        var act = async () => await _service.DeleteAsync(999);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task DeleteAsync_LogsWarningWhenAttachmentNotFound()
    {
        // Act
        await _service.DeleteAsync(999);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("not found")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_LogsWarningWhenFileDeleteFails()
    {
        // Arrange
        var attachment = TestDataBuilder.CreateAttachment(1, "stubborn.txt", filePath: "2024/12/stubborn.txt");
        _context.Attachments.Add(attachment);
        await _context.SaveChangesAsync();

        _fileStorageServiceMock
            .Setup(x => x.DeleteFileAsync("2024/12/stubborn.txt"))
            .ReturnsAsync(false);

        // Act
        await _service.DeleteAsync(1);

        // Assert - attachment should still be deleted from database
        using var assertContext = _contextFactory.CreateDbContext();
        var deletedAttachment = await assertContext.Attachments.FindAsync(1);
        deletedAttachment.Should().BeNull();

        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Could not delete file")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_SkipsFileDeleteWhenFilePathEmpty()
    {
        // Arrange
        var attachment = TestDataBuilder.CreateAttachment(1, "no-path.txt", filePath: "");
        _context.Attachments.Add(attachment);
        await _context.SaveChangesAsync();

        // Act
        await _service.DeleteAsync(1);

        // Assert
        using var assertContext = _contextFactory.CreateDbContext();
        var deletedAttachment = await assertContext.Attachments.FindAsync(1);
        deletedAttachment.Should().BeNull();

        _fileStorageServiceMock.Verify(
            x => x.DeleteFileAsync(It.IsAny<string>()),
            Times.Never);
    }

    #endregion

    public void Dispose()
    {
        _context.Dispose();
    }
}
