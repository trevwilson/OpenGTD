using GTDApp.Features.Attachments;
using GTDApp.Tests.Helpers;
using Microsoft.Extensions.Logging;

namespace GTDApp.Tests.Features.Attachments;

/// <summary>
/// Unit tests for AttachmentService.
/// </summary>
public class AttachmentServiceTests : ServiceTestBase
{
    private Mock<IFileStorageService> _fileStorageServiceMock = null!;
    private Mock<ILogger<AttachmentService>> _loggerMock = null!;
    private AttachmentService _service = null!;

    [Before(Test)]
    public void SetUpMocks()
    {
        _fileStorageServiceMock = new Mock<IFileStorageService>();
        _loggerMock = new Mock<ILogger<AttachmentService>>();
        _service = new AttachmentService(ContextFactory, _fileStorageServiceMock.Object, _loggerMock.Object);
    }

    #region CreateAsync Tests

    [Test]
    public async Task CreateAsync_ValidDto_CreatesAttachment()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Test Inbox Item");
        Context.InboxItems.Add(inboxItem);
        await Context.SaveChangesAsync();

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
        using var assertContext = ContextFactory.CreateDbContext();
        var savedAttachment = await assertContext.Attachments.FindAsync(result.Id);
        savedAttachment.Should().NotBeNull();
        savedAttachment!.InboxItemId.Should().Be(inboxItem.Id);
    }

    [Test]
    public async Task CreateAsync_WithActionItemId_CreatesAttachmentForAction()
    {
        // Arrange
        var actionItem = TestDataBuilder.CreateActionItem("Test Action");
        Context.ActionItems.Add(actionItem);
        await Context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateCreateAttachmentDto(
            fileName: "notes.txt",
            actionItemId: actionItem.Id);

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();

        using var assertContext = ContextFactory.CreateDbContext();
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
        Context.Projects.Add(project);
        await Context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateCreateAttachmentDto(
            fileName: "spec.docx",
            projectId: project.Id);

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();

        using var assertContext = ContextFactory.CreateDbContext();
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
        Context.InboxItems.AddRange(inboxItem, otherInboxItem);
        await Context.SaveChangesAsync();

        var attachment1 = TestDataBuilder.CreateAttachment("file1.txt", inboxItemId: inboxItem.Id);
        var attachment2 = TestDataBuilder.CreateAttachment("file2.txt", inboxItemId: inboxItem.Id);
        var otherAttachment = TestDataBuilder.CreateAttachment("other.txt", inboxItemId: otherInboxItem.Id);

        Context.Attachments.AddRange(attachment1, attachment2, otherAttachment);
        await Context.SaveChangesAsync();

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
        var result = await _service.GetByInboxItemIdAsync(Guid.NewGuid());

        // Assert
        result.Should().BeEmpty();
    }

    [Test]
    public async Task GetByInboxItemIdAsync_ReturnsAttachmentsOrderedByCreatedAt()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Test Item");
        Context.InboxItems.Add(inboxItem);
        await Context.SaveChangesAsync();

        var attachment1 = TestDataBuilder.CreateAttachment("first.txt", inboxItemId: inboxItem.Id);
        attachment1.CreatedAt = DateTime.UtcNow.AddHours(-2);

        var attachment2 = TestDataBuilder.CreateAttachment("second.txt", inboxItemId: inboxItem.Id);
        attachment2.CreatedAt = DateTime.UtcNow.AddHours(-1);

        var attachment3 = TestDataBuilder.CreateAttachment("third.txt", inboxItemId: inboxItem.Id);
        attachment3.CreatedAt = DateTime.UtcNow;

        Context.Attachments.AddRange(attachment1, attachment2, attachment3);
        await Context.SaveChangesAsync();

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
        Context.Attachments.Add(attachment);
        await Context.SaveChangesAsync();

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
        var result = await _service.GetByIdAsync(Guid.NewGuid());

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
        Context.ActionItems.Add(actionItem);
        await Context.SaveChangesAsync();

        var attachment1 = TestDataBuilder.CreateAttachment("action-file1.txt", actionItemId: actionItem.Id);
        var attachment2 = TestDataBuilder.CreateAttachment("action-file2.txt", actionItemId: actionItem.Id);

        Context.Attachments.AddRange(attachment1, attachment2);
        await Context.SaveChangesAsync();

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
        var result = await _service.GetByActionItemIdAsync(Guid.NewGuid());

        // Assert
        result.Should().BeEmpty();
    }

    [Test]
    public async Task CreateAsync_WithReferenceItemId_CreatesAttachmentForReference()
    {
        // Arrange
        var referenceItem = TestDataBuilder.CreateReferenceItem("Test Reference");
        Context.ReferenceItems.Add(referenceItem);
        await Context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateCreateAttachmentDto(
            fileName: "reference-doc.pdf",
            referenceItemId: referenceItem.Id);

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();

        using var assertContext = ContextFactory.CreateDbContext();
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
        Context.Projects.Add(project);
        await Context.SaveChangesAsync();

        var attachment1 = TestDataBuilder.CreateAttachment("project-file1.txt", projectId: project.Id);
        var attachment2 = TestDataBuilder.CreateAttachment("project-file2.txt", projectId: project.Id);

        Context.Attachments.AddRange(attachment1, attachment2);
        await Context.SaveChangesAsync();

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
        var result = await _service.GetByProjectIdAsync(Guid.NewGuid());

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
        Context.ReferenceItems.Add(referenceItem);
        await Context.SaveChangesAsync();

        var attachment1 = TestDataBuilder.CreateAttachment("ref-file1.txt", referenceItemId: referenceItem.Id);
        var attachment2 = TestDataBuilder.CreateAttachment("ref-file2.txt", referenceItemId: referenceItem.Id);

        Context.Attachments.AddRange(attachment1, attachment2);
        await Context.SaveChangesAsync();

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
        var result = await _service.GetByReferenceItemIdAsync(Guid.NewGuid());

        // Assert
        result.Should().BeEmpty();
    }

    [Test]
    public async Task GetByReferenceItemIdAsync_ReturnsAttachmentsOrderedByCreatedAt()
    {
        // Arrange
        var referenceItem = TestDataBuilder.CreateReferenceItem("Test Reference");
        Context.ReferenceItems.Add(referenceItem);
        await Context.SaveChangesAsync();

        var attachment1 = TestDataBuilder.CreateAttachment("first.txt", referenceItemId: referenceItem.Id);
        attachment1.CreatedAt = DateTime.UtcNow.AddHours(-2);

        var attachment2 = TestDataBuilder.CreateAttachment("second.txt", referenceItemId: referenceItem.Id);
        attachment2.CreatedAt = DateTime.UtcNow.AddHours(-1);

        var attachment3 = TestDataBuilder.CreateAttachment("third.txt", referenceItemId: referenceItem.Id);
        attachment3.CreatedAt = DateTime.UtcNow;

        Context.Attachments.AddRange(attachment1, attachment2, attachment3);
        await Context.SaveChangesAsync();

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
        Context.Attachments.Add(attachment);
        await Context.SaveChangesAsync();

        _fileStorageServiceMock
            .Setup(x => x.DeleteFileAsync("2024/12/xyz_to-delete.txt"))
            .ReturnsAsync(true);

        // Act
        await _service.DeleteAsync(attachment.Id);

        // Assert
        using var assertContext = ContextFactory.CreateDbContext();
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
        var act = async () => await _service.DeleteAsync(Guid.NewGuid());

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Test]
    public async Task DeleteAsync_LogsWarningWhenAttachmentNotFound()
    {
        // Act
        await _service.DeleteAsync(Guid.NewGuid());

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
        Context.Attachments.Add(attachment);
        await Context.SaveChangesAsync();

        _fileStorageServiceMock
            .Setup(x => x.DeleteFileAsync("2024/12/stubborn.txt"))
            .ReturnsAsync(false);

        // Act
        await _service.DeleteAsync(attachment.Id);

        // Assert - attachment should still be deleted from database
        using var assertContext = ContextFactory.CreateDbContext();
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
        Context.Attachments.Add(attachment);
        await Context.SaveChangesAsync();

        // Act
        await _service.DeleteAsync(attachment.Id);

        // Assert
        using var assertContext = ContextFactory.CreateDbContext();
        var deletedAttachment = await assertContext.Attachments.FindAsync(attachment.Id);
        deletedAttachment.Should().BeNull();

        _fileStorageServiceMock.Verify(
            x => x.DeleteFileAsync(It.IsAny<string>()),
            Times.Never);
    }

    #endregion
}
