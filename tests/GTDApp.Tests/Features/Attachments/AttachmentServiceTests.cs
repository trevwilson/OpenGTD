using GTDApp.Features.Attachments;
using GTDApp.Shared.Persistence;
using GTDApp.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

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

    [Test]
    public async Task CreateAsync_ValidDto_CreatesAttachment()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Test Inbox Item");
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateCreateAttachmentDto(
            fileName: "document.pdf",
            filePath: "2024/12/abc123_document.pdf",
            mimeType: "application/pdf",
            fileSize: 2048,
            inboxItemId: inboxItem.Id);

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
        savedAttachment!.InboxItemId.Should().Be(inboxItem.Id);
    }

    [Test]
    public async Task CreateAsync_WithActionItemId_CreatesAttachmentForAction()
    {
        // Arrange
        var actionItem = TestDataBuilder.CreateActionItem("Test Action");
        _context.ActionItems.Add(actionItem);
        await _context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateCreateAttachmentDto(
            fileName: "notes.txt",
            actionItemId: actionItem.Id);

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();

        using var assertContext = _contextFactory.CreateDbContext();
        var savedAttachment = await assertContext.Attachments.FindAsync(result.Id);
        savedAttachment.Should().NotBeNull();
        savedAttachment!.ActionItemId.Should().Be(actionItem.Id);
        savedAttachment.InboxItemId.Should().BeNull();
        savedAttachment.ProjectId.Should().BeNull();
    }

    [Test]
    public async Task CreateAsync_WithProjectId_CreatesAttachmentForProject()
    {
        // Arrange
        var project = TestDataBuilder.CreateProject("Test Project");
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateCreateAttachmentDto(
            fileName: "spec.docx",
            projectId: project.Id);

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();

        using var assertContext = _contextFactory.CreateDbContext();
        var savedAttachment = await assertContext.Attachments.FindAsync(result.Id);
        savedAttachment.Should().NotBeNull();
        savedAttachment!.ProjectId.Should().Be(project.Id);
        savedAttachment.InboxItemId.Should().BeNull();
        savedAttachment.ActionItemId.Should().BeNull();
    }

    [Test]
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

    [Test]
    public async Task GetByInboxItemIdAsync_ReturnsAttachmentsForInboxItem()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Test Item");
        var otherInboxItem = TestDataBuilder.CreateInboxItem("Other Item");
        _context.InboxItems.AddRange(inboxItem, otherInboxItem);
        await _context.SaveChangesAsync();

        var attachment1 = TestDataBuilder.CreateAttachment("file1.txt", inboxItemId: inboxItem.Id);
        var attachment2 = TestDataBuilder.CreateAttachment("file2.txt", inboxItemId: inboxItem.Id);
        var otherAttachment = TestDataBuilder.CreateAttachment("other.txt", inboxItemId: otherInboxItem.Id);

        _context.Attachments.AddRange(attachment1, attachment2, otherAttachment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByInboxItemIdAsync(inboxItem.Id);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(a => a.FileName == "file1.txt");
        result.Should().Contain(a => a.FileName == "file2.txt");
        result.Should().NotContain(a => a.FileName == "other.txt");
    }

    [Test]
    public async Task GetByInboxItemIdAsync_ReturnsEmptyListWhenNoAttachments()
    {
        // Act
        var result = await _service.GetByInboxItemIdAsync(999);

        // Assert
        result.Should().BeEmpty();
    }

    [Test]
    public async Task GetByInboxItemIdAsync_ReturnsAttachmentsOrderedByCreatedAt()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Test Item");
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var attachment1 = TestDataBuilder.CreateAttachment("first.txt", inboxItemId: inboxItem.Id);
        attachment1.CreatedAt = DateTime.UtcNow.AddHours(-2);

        var attachment2 = TestDataBuilder.CreateAttachment("second.txt", inboxItemId: inboxItem.Id);
        attachment2.CreatedAt = DateTime.UtcNow.AddHours(-1);

        var attachment3 = TestDataBuilder.CreateAttachment("third.txt", inboxItemId: inboxItem.Id);
        attachment3.CreatedAt = DateTime.UtcNow;

        _context.Attachments.AddRange(attachment1, attachment2, attachment3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByInboxItemIdAsync(inboxItem.Id);

        // Assert
        result.Should().HaveCount(3);
        result[0].FileName.Should().Be("first.txt");
        result[1].FileName.Should().Be("second.txt");
        result[2].FileName.Should().Be("third.txt");
    }

    #endregion

    #region GetByIdAsync Tests

    [Test]
    public async Task GetByIdAsync_ExistingAttachment_ReturnsAttachment()
    {
        // Arrange
        var attachment = TestDataBuilder.CreateAttachment("test-file.txt", filePath: "2024/12/abc_test-file.txt");
        _context.Attachments.Add(attachment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByIdAsync(attachment.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(attachment.Id);
        result.FileName.Should().Be("test-file.txt");
        result.FilePath.Should().Be("2024/12/abc_test-file.txt");
    }

    [Test]
    public async Task GetByIdAsync_NonExistentAttachment_ReturnsNull()
    {
        // Act
        var result = await _service.GetByIdAsync(999);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region GetByActionItemIdAsync Tests

    [Test]
    public async Task GetByActionItemIdAsync_ReturnsAttachmentsForActionItem()
    {
        // Arrange
        var actionItem = TestDataBuilder.CreateActionItem("Test Action");
        _context.ActionItems.Add(actionItem);
        await _context.SaveChangesAsync();

        var attachment1 = TestDataBuilder.CreateAttachment("action-file1.txt", actionItemId: actionItem.Id);
        var attachment2 = TestDataBuilder.CreateAttachment("action-file2.txt", actionItemId: actionItem.Id);

        _context.Attachments.AddRange(attachment1, attachment2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByActionItemIdAsync(actionItem.Id);

        // Assert
        result.Should().HaveCount(2);
        result.Should().OnlyContain(a => a.FileName.StartsWith("action-file"));
    }

    [Test]
    public async Task GetByActionItemIdAsync_ReturnsEmptyListWhenNoAttachments()
    {
        // Act
        var result = await _service.GetByActionItemIdAsync(999);

        // Assert
        result.Should().BeEmpty();
    }

    [Test]
    public async Task CreateAsync_WithReferenceItemId_CreatesAttachmentForReference()
    {
        // Arrange
        var referenceItem = TestDataBuilder.CreateReferenceItem("Test Reference");
        _context.ReferenceItems.Add(referenceItem);
        await _context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateCreateAttachmentDto(
            fileName: "reference-doc.pdf",
            referenceItemId: referenceItem.Id);

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();

        using var assertContext = _contextFactory.CreateDbContext();
        var savedAttachment = await assertContext.Attachments.FindAsync(result.Id);
        savedAttachment.Should().NotBeNull();
        savedAttachment!.ReferenceItemId.Should().Be(referenceItem.Id);
        savedAttachment.InboxItemId.Should().BeNull();
        savedAttachment.ActionItemId.Should().BeNull();
        savedAttachment.ProjectId.Should().BeNull();
    }

    #endregion

    #region GetByProjectIdAsync Tests

    [Test]
    public async Task GetByProjectIdAsync_ReturnsAttachmentsForProject()
    {
        // Arrange
        var project = TestDataBuilder.CreateProject("Test Project");
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        var attachment1 = TestDataBuilder.CreateAttachment("project-file1.txt", projectId: project.Id);
        var attachment2 = TestDataBuilder.CreateAttachment("project-file2.txt", projectId: project.Id);

        _context.Attachments.AddRange(attachment1, attachment2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByProjectIdAsync(project.Id);

        // Assert
        result.Should().HaveCount(2);
        result.Should().OnlyContain(a => a.FileName.StartsWith("project-file"));
    }

    [Test]
    public async Task GetByProjectIdAsync_ReturnsEmptyListWhenNoAttachments()
    {
        // Act
        var result = await _service.GetByProjectIdAsync(999);

        // Assert
        result.Should().BeEmpty();
    }

    #endregion

    #region GetByReferenceItemIdAsync Tests

    [Test]
    public async Task GetByReferenceItemIdAsync_ReturnsAttachmentsForReferenceItem()
    {
        // Arrange
        var referenceItem = TestDataBuilder.CreateReferenceItem("Test Reference");
        _context.ReferenceItems.Add(referenceItem);
        await _context.SaveChangesAsync();

        var attachment1 = TestDataBuilder.CreateAttachment("ref-file1.txt", referenceItemId: referenceItem.Id);
        var attachment2 = TestDataBuilder.CreateAttachment("ref-file2.txt", referenceItemId: referenceItem.Id);

        _context.Attachments.AddRange(attachment1, attachment2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByReferenceItemIdAsync(referenceItem.Id);

        // Assert
        result.Should().HaveCount(2);
        result.Should().OnlyContain(a => a.FileName.StartsWith("ref-file"));
    }

    [Test]
    public async Task GetByReferenceItemIdAsync_ReturnsEmptyListWhenNoAttachments()
    {
        // Act
        var result = await _service.GetByReferenceItemIdAsync(999);

        // Assert
        result.Should().BeEmpty();
    }

    [Test]
    public async Task GetByReferenceItemIdAsync_ReturnsAttachmentsOrderedByCreatedAt()
    {
        // Arrange
        var referenceItem = TestDataBuilder.CreateReferenceItem("Test Reference");
        _context.ReferenceItems.Add(referenceItem);
        await _context.SaveChangesAsync();

        var attachment1 = TestDataBuilder.CreateAttachment("first.txt", referenceItemId: referenceItem.Id);
        attachment1.CreatedAt = DateTime.UtcNow.AddHours(-2);

        var attachment2 = TestDataBuilder.CreateAttachment("second.txt", referenceItemId: referenceItem.Id);
        attachment2.CreatedAt = DateTime.UtcNow.AddHours(-1);

        var attachment3 = TestDataBuilder.CreateAttachment("third.txt", referenceItemId: referenceItem.Id);
        attachment3.CreatedAt = DateTime.UtcNow;

        _context.Attachments.AddRange(attachment1, attachment2, attachment3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByReferenceItemIdAsync(referenceItem.Id);

        // Assert
        result.Should().HaveCount(3);
        result[0].FileName.Should().Be("first.txt");
        result[1].FileName.Should().Be("second.txt");
        result[2].FileName.Should().Be("third.txt");
    }

    #endregion

    #region DeleteAsync Tests

    [Test]
    public async Task DeleteAsync_DeletesAttachmentAndFile()
    {
        // Arrange
        var attachment = TestDataBuilder.CreateAttachment("to-delete.txt", filePath: "2024/12/xyz_to-delete.txt");
        _context.Attachments.Add(attachment);
        await _context.SaveChangesAsync();

        _fileStorageServiceMock
            .Setup(x => x.DeleteFileAsync("2024/12/xyz_to-delete.txt"))
            .ReturnsAsync(true);

        // Act
        await _service.DeleteAsync(attachment.Id);

        // Assert
        using var assertContext = _contextFactory.CreateDbContext();
        var deletedAttachment = await assertContext.Attachments.FindAsync(attachment.Id);
        deletedAttachment.Should().BeNull();

        _fileStorageServiceMock.Verify(
            x => x.DeleteFileAsync("2024/12/xyz_to-delete.txt"),
            Times.Once);
    }

    [Test]
    public async Task DeleteAsync_DoesNotThrowWhenAttachmentNotFound()
    {
        // Act
        var act = async () => await _service.DeleteAsync(999);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Test]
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

    [Test]
    public async Task DeleteAsync_LogsWarningWhenFileDeleteFails()
    {
        // Arrange
        var attachment = TestDataBuilder.CreateAttachment("stubborn.txt", filePath: "2024/12/stubborn.txt");
        _context.Attachments.Add(attachment);
        await _context.SaveChangesAsync();

        _fileStorageServiceMock
            .Setup(x => x.DeleteFileAsync("2024/12/stubborn.txt"))
            .ReturnsAsync(false);

        // Act
        await _service.DeleteAsync(attachment.Id);

        // Assert - attachment should still be deleted from database
        using var assertContext = _contextFactory.CreateDbContext();
        var deletedAttachment = await assertContext.Attachments.FindAsync(attachment.Id);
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

    [Test]
    public async Task DeleteAsync_SkipsFileDeleteWhenFilePathEmpty()
    {
        // Arrange
        var attachment = TestDataBuilder.CreateAttachment("no-path.txt", filePath: "");
        _context.Attachments.Add(attachment);
        await _context.SaveChangesAsync();

        // Act
        await _service.DeleteAsync(attachment.Id);

        // Assert
        using var assertContext = _contextFactory.CreateDbContext();
        var deletedAttachment = await assertContext.Attachments.FindAsync(attachment.Id);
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
