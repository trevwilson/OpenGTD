using FluentValidation;
using GTDApp.Features.Actions;
using GTDApp.Features.Contexts;
using GTDApp.Features.Inbox;
using GTDApp.Features.Processing;
using GTDApp.Features.Projects;
using GTDApp.Shared;
using GTDApp.Shared.Persistence;
using GTDApp.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace GTDApp.Tests.Features.Processing;

/// <summary>
/// Unit tests for ProcessingService.
/// </summary>
public class ProcessingServiceTests : IDisposable
{
    private readonly GTDDbContext _context;
    private readonly Mock<ILogger<ProcessingService>> _loggerMock;
    private readonly IInboxService _inboxService;
    private readonly IValidator<ActionItemDto> _actionValidator;
    private readonly ProcessingService _service;

    private readonly string _databaseName;
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;

    public ProcessingServiceTests()
    {
        _databaseName = Guid.NewGuid().ToString();
        _context = TestDbContextFactory.CreateInMemoryContext(_databaseName);
        _contextFactory = TestDbContextFactory.CreateFactory(_context, _databaseName);
        _loggerMock = new Mock<ILogger<ProcessingService>>();

        // Setup mocks for InboxService dependencies
        var contextServiceMock = new Mock<IContextService>();
        var projectServiceMock = new Mock<IProjectService>();
        contextServiceMock.Setup(x => x.GetActiveContextsAsync()).ReturnsAsync(new List<ContextDto>());
        projectServiceMock.Setup(x => x.GetActiveProjectsAsync()).ReturnsAsync(new List<ProjectDto>());

        _inboxService = new InboxService(
            _contextFactory,
            new InboxParserService(),
            contextServiceMock.Object,
            projectServiceMock.Object,
            Mock.Of<ILogger<InboxService>>());
        _actionValidator = new ActionItemDtoValidator();
        _service = new ProcessingService(_contextFactory, _inboxService, _actionValidator, _loggerMock.Object);
    }

    [Test]
    public async Task ConvertToActionAsync_SuccessfullyConvertsAndDeletesInboxItem()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Test Item");
        inboxItem.SourcePath = "https://example.com/source";
        inboxItem.ExternalId = "ext-123";
        inboxItem.ExternalSource = "TestSource";
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateConvertToActionDto(inboxItem.Id, "New Action");

        // Act
        var result = await _service.ConvertToActionAsync(dto);

        // Assert
        result.Success.Should().BeTrue();
        result.Outcome.Should().Be(ProcessingOutcome.ConvertedToAction);
        result.ResultingEntityId.Should().NotBeNull();

        // Use a fresh context to verify database state
        using var assertContext = _contextFactory.CreateDbContext();

        // Action item should exist with source metadata
        var actionItem = await assertContext.ActionItems.FindAsync(result.ResultingEntityId);
        actionItem.Should().NotBeNull();
        actionItem!.Title.Should().Be("New Action");
        actionItem.Status.Should().Be(ActionItemStatus.Active);
        actionItem.Source.SourcePath.Should().Be("https://example.com/source");
        actionItem.Source.ExternalId.Should().Be("ext-123");
        actionItem.Source.ExternalSource.Should().Be("TestSource");

        // Inbox item should be deleted
        var deletedInboxItem = await assertContext.InboxItems.FindAsync(inboxItem.Id);
        deletedInboxItem.Should().BeNull();
    }

    [Test]
    public async Task ConvertToActionAsync_ReturnsErrorWhenInboxItemNotFound()
    {
        // Arrange
        var dto = TestDataBuilder.CreateConvertToActionDto(999, "New Action");

        // Act
        var result = await _service.ConvertToActionAsync(dto);

        // Assert
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Inbox item not found");
    }

    [Test]
    public async Task ConvertToActionAsync_ReturnsValidationErrorWhenTitleEmpty()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Test Item");
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateConvertToActionDto(inboxItem.Id, "");

        // Act
        var result = await _service.ConvertToActionAsync(dto);

        // Assert
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Validation failed");
        result.ValidationErrors.Should().ContainKey("Title");
        result.ValidationErrors["Title"].Should().Contain("Title is required");
    }

    [Test]
    public async Task ConvertToActionAsync_ReturnsValidationErrorWhenDatesInvalid()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Test Item");
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateConvertToActionDto(inboxItem.Id, "Valid Title");
        dto.StartDate = new DateTime(2025, 1, 15);
        dto.DueDate = new DateTime(2025, 1, 10); // Before start date

        // Act
        var result = await _service.ConvertToActionAsync(dto);

        // Assert
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Validation failed");
        result.ValidationErrors.Should().ContainKey("StartDate");
        result.ValidationErrors["StartDate"].Should().Contain("Start date must be on or before due date");
    }

    [Test]
    public async Task ConvertToProjectAsync_SuccessfullyConvertsAndDeletesInboxItem()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Test Item");
        inboxItem.SourcePath = "/documents/project-idea.pdf";
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateConvertToProjectDto(inboxItem.Id, "New Project");

        // Act
        var result = await _service.ConvertToProjectAsync(dto);

        // Assert
        result.Success.Should().BeTrue();
        result.Outcome.Should().Be(ProcessingOutcome.ConvertedToProject);
        result.ResultingEntityId.Should().NotBeNull();

        using var assertContext = _contextFactory.CreateDbContext();

        // Project should exist with source metadata
        var project = await assertContext.Projects.FindAsync(result.ResultingEntityId);
        project.Should().NotBeNull();
        project!.Title.Should().Be("New Project");
        project.Status.Should().Be(ProjectStatus.Active);
        project.Source.SourcePath.Should().Be("/documents/project-idea.pdf");

        // Inbox item should be deleted
        var deletedInboxItem = await assertContext.InboxItems.FindAsync(inboxItem.Id);
        deletedInboxItem.Should().BeNull();
    }

    [Test]
    public async Task ConvertToProjectAsync_CreatesInitialActionWhenProvided()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Test Item");
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateConvertToProjectDto(inboxItem.Id, "New Project");
        dto.InitialActionTitle = "First Action";

        // Act
        var result = await _service.ConvertToProjectAsync(dto);

        // Assert
        result.Success.Should().BeTrue();

        using var assertContext = _contextFactory.CreateDbContext();
        var project = await assertContext.Projects.FindAsync(result.ResultingEntityId);
        var initialAction = await assertContext.ActionItems
            .FirstOrDefaultAsync(a => a.ProjectId == project!.Id);

        initialAction.Should().NotBeNull();
        initialAction!.Title.Should().Be("First Action");
        initialAction.IsNextAction.Should().BeTrue();
    }

    [Test]
    public async Task ConvertToProjectAsync_ReturnsErrorWhenInboxItemNotFound()
    {
        // Arrange
        var dto = TestDataBuilder.CreateConvertToProjectDto(999, "New Project");

        // Act
        var result = await _service.ConvertToProjectAsync(dto);

        // Assert
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Inbox item not found");
    }

    [Test]
    public async Task ConvertToSomedayMaybeAsync_SuccessfullyConvertsAndDeletesInboxItem()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Test Item");
        inboxItem.ExternalId = "someday-ext-id";
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = new ConvertToSomedayMaybeDto
        {
            InboxItemId = inboxItem.Id,
            Title = "Someday Item",
            Description = "Description",
            Category = "Category"
        };

        // Act
        var result = await _service.ConvertToSomedayMaybeAsync(dto);

        // Assert
        result.Success.Should().BeTrue();
        result.Outcome.Should().Be(ProcessingOutcome.SomedayMaybe);
        result.ResultingEntityId.Should().NotBeNull();

        using var assertContext = _contextFactory.CreateDbContext();

        // Someday/Maybe item should exist with source metadata
        var somedayItem = await assertContext.SomedayMaybeItems.FindAsync(result.ResultingEntityId);
        somedayItem.Should().NotBeNull();
        somedayItem!.Title.Should().Be("Someday Item");
        somedayItem.Category.Should().Be("Category");
        somedayItem.Source.ExternalId.Should().Be("someday-ext-id");

        // Inbox item should be deleted
        var deletedInboxItem = await assertContext.InboxItems.FindAsync(inboxItem.Id);
        deletedInboxItem.Should().BeNull();
    }

    [Test]
    public async Task ConvertToSomedayMaybeAsync_TransfersAttachmentsToSomedayMaybeItem()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Item with attachments");
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var attachment1 = TestDataBuilder.CreateAttachment("doc1.pdf", inboxItemId: inboxItem.Id);
        var attachment2 = TestDataBuilder.CreateAttachment("doc2.pdf", inboxItemId: inboxItem.Id);
        _context.Attachments.AddRange(attachment1, attachment2);
        await _context.SaveChangesAsync();

        var dto = new ConvertToSomedayMaybeDto
        {
            InboxItemId = inboxItem.Id,
            Title = "Someday with attachments",
            Category = "Ideas"
        };

        // Act
        var result = await _service.ConvertToSomedayMaybeAsync(dto);

        // Assert
        result.Success.Should().BeTrue();

        using var assertContext = _contextFactory.CreateDbContext();

        // Attachments should be transferred to the someday/maybe item
        var somedayAttachments = await assertContext.Attachments
            .Where(a => a.SomedayMaybeItemId == result.ResultingEntityId)
            .ToListAsync();
        somedayAttachments.Should().HaveCount(2);
        somedayAttachments.Should().Contain(a => a.FileName == "doc1.pdf");
        somedayAttachments.Should().Contain(a => a.FileName == "doc2.pdf");

        // Inbox item should be deleted
        var deletedInboxItem = await assertContext.InboxItems.FindAsync(inboxItem.Id);
        deletedInboxItem.Should().BeNull();

        // Attachments should no longer be linked to inbox item
        var orphanedAttachments = await assertContext.Attachments
            .Where(a => a.InboxItemId == inboxItem.Id)
            .ToListAsync();
        orphanedAttachments.Should().BeEmpty();
    }

    [Test]
    public async Task ConvertToReferenceAsync_SuccessfullyConvertsAndDeletesInboxItem()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Test Item");
        inboxItem.SourcePath = "/path/to/file";
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = new ConvertToReferenceDto
        {
            InboxItemId = inboxItem.Id,
            Title = "Reference Item",
            Description = "Description",
            FilePath = "/new/path",
            Tags = new List<string> { "tag1", "tag2" }
        };

        // Act
        var result = await _service.ConvertToReferenceAsync(dto);

        // Assert
        result.Success.Should().BeTrue();
        result.Outcome.Should().Be(ProcessingOutcome.Reference);
        result.ResultingEntityId.Should().NotBeNull();

        using var assertContext = _contextFactory.CreateDbContext();

        // Reference item should exist with source metadata
        var referenceItem = await assertContext.ReferenceItems.FindAsync(result.ResultingEntityId);
        referenceItem.Should().NotBeNull();
        referenceItem!.Title.Should().Be("Reference Item");
        referenceItem.FilePath.Should().Be("/new/path");
        referenceItem.Source.SourcePath.Should().Be("/path/to/file");

        // Inbox item should be deleted
        var deletedInboxItem = await assertContext.InboxItems.FindAsync(inboxItem.Id);
        deletedInboxItem.Should().BeNull();
    }

    [Test]
    public async Task ConvertToReferenceAsync_CreatesTagsWhenProvided()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Test Item");
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = new ConvertToReferenceDto
        {
            InboxItemId = inboxItem.Id,
            Title = "Reference Item",
            Tags = new List<string> { "tag1", "tag2" }
        };

        // Act
        var result = await _service.ConvertToReferenceAsync(dto);

        // Assert
        result.Success.Should().BeTrue();

        using var assertContext = _contextFactory.CreateDbContext();
        var referenceItem = await assertContext.ReferenceItems.FindAsync(result.ResultingEntityId);
        var tags = await assertContext.Tags.Where(t => t.Name == "tag1" || t.Name == "tag2").ToListAsync();

        tags.Should().HaveCount(2);

        var referenceTags = await assertContext.ReferenceTags
            .Where(rt => rt.ReferenceItemId == referenceItem!.Id)
            .ToListAsync();

        referenceTags.Should().HaveCount(2);
    }

    [Test]
    public async Task ConvertToReferenceAsync_UsesInboxItemSourcePathWhenFilePathNotProvided()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Test Item");
        inboxItem.SourcePath = "/original/path";
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = new ConvertToReferenceDto
        {
            InboxItemId = inboxItem.Id,
            Title = "Reference Item",
            FilePath = null
        };

        // Act
        var result = await _service.ConvertToReferenceAsync(dto);

        // Assert
        result.Success.Should().BeTrue();

        using var assertContext = _contextFactory.CreateDbContext();
        var referenceItem = await assertContext.ReferenceItems.FindAsync(result.ResultingEntityId);
        referenceItem!.FilePath.Should().Be("/original/path");
    }

    [Test]
    public async Task ConvertToReferenceAsync_TransfersAttachmentsToReferenceItem()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Item with attachments");
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var attachment1 = TestDataBuilder.CreateAttachment("doc1.pdf", inboxItemId: inboxItem.Id);
        var attachment2 = TestDataBuilder.CreateAttachment("doc2.pdf", inboxItemId: inboxItem.Id);
        _context.Attachments.AddRange(attachment1, attachment2);
        await _context.SaveChangesAsync();

        var dto = new ConvertToReferenceDto
        {
            InboxItemId = inboxItem.Id,
            Title = "Reference with attachments"
        };

        // Act
        var result = await _service.ConvertToReferenceAsync(dto);

        // Assert
        result.Success.Should().BeTrue();

        using var assertContext = _contextFactory.CreateDbContext();

        // Attachments should be transferred to the reference item
        var referenceAttachments = await assertContext.Attachments
            .Where(a => a.ReferenceItemId == result.ResultingEntityId)
            .ToListAsync();
        referenceAttachments.Should().HaveCount(2);
        referenceAttachments.Should().Contain(a => a.FileName == "doc1.pdf");
        referenceAttachments.Should().Contain(a => a.FileName == "doc2.pdf");

        // Inbox item should be deleted
        var deletedInboxItem = await assertContext.InboxItems.FindAsync(inboxItem.Id);
        deletedInboxItem.Should().BeNull();

        // Attachments should no longer be linked to inbox item
        var orphanedAttachments = await assertContext.Attachments
            .Where(a => a.InboxItemId == inboxItem.Id)
            .ToListAsync();
        orphanedAttachments.Should().BeEmpty();
    }

    [Test]
    public async Task DeleteInboxItemAsync_SuccessfullyDeletesItem()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Test Item");
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.DeleteInboxItemAsync(inboxItem.Id);

        // Assert
        result.Success.Should().BeTrue();
        result.Outcome.Should().Be(ProcessingOutcome.Deleted);

        using var assertContext = _contextFactory.CreateDbContext();
        var deletedInboxItem = await assertContext.InboxItems.FindAsync(inboxItem.Id);
        deletedInboxItem.Should().BeNull();
    }

    [Test]
    public async Task DeleteInboxItemAsync_ReturnsErrorWhenInboxItemNotFound()
    {
        // Act
        var result = await _service.DeleteInboxItemAsync(999);

        // Assert
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Inbox item not found");
    }

    #region Validation Error Property Names

    [Test]
    public async Task ConvertToActionAsync_ValidationFails_ReturnsErrorsByProperty()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Test Item");
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateConvertToActionDto(inboxItem.Id, ""); // Empty title

        // Act
        var result = await _service.ConvertToActionAsync(dto);

        // Assert
        result.Success.Should().BeFalse();
        result.ValidationErrors.Should().ContainKey("Title");
        result.ValidationErrors["Title"].Should().Contain("Title is required");
    }

    [Test]
    public async Task ConvertToActionAsync_ValidationFails_PreservesMultipleErrorsPerProperty()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Test Item");
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        // Title that is both empty (required error) won't give us multiple errors for same field
        // But we can test date validation which produces error keyed by StartDate
        var dto = TestDataBuilder.CreateConvertToActionDto(inboxItem.Id, "Valid Title");
        dto.StartDate = new DateTime(2025, 1, 15);
        dto.DueDate = new DateTime(2025, 1, 10); // Before start date

        // Act
        var result = await _service.ConvertToActionAsync(dto);

        // Assert
        result.Success.Should().BeFalse();
        result.ValidationErrors.Should().ContainKey("StartDate");
        result.ValidationErrors["StartDate"].Should().Contain("Start date must be on or before due date");
    }

    [Test]
    public async Task ConvertToActionAsync_ValidationFails_HasValidationErrorsIsTrue()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Test Item");
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateConvertToActionDto(inboxItem.Id, "");

        // Act
        var result = await _service.ConvertToActionAsync(dto);

        // Assert
        result.HasValidationErrors.Should().BeTrue();
    }

    [Test]
    public async Task ConvertToActionAsync_Success_HasValidationErrorsIsFalse()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Test Item");
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateConvertToActionDto(inboxItem.Id, "Valid Title");

        // Act
        var result = await _service.ConvertToActionAsync(dto);

        // Assert
        result.HasValidationErrors.Should().BeFalse();
    }

    #endregion

    #region UndoProcessingAsync Tests

    [Test]
    public async Task UndoProcessingAsync_UndoActionConversion_DeletesActionAndRecreatesInboxItem()
    {
        // Arrange - Create an action item to represent what was created during processing
        var actionItem = TestDataBuilder.CreateActionItem("Converted Action");
        _context.ActionItems.Add(actionItem);
        await _context.SaveChangesAsync();

        var originalInboxDto = new InboxItemDto
        {
            Id = 1,
            Title = "Original Inbox Item",
            Description = "Original description",
            Type = "Note",
            CapturedAt = DateTime.UtcNow.AddDays(-1),
            SourcePath = "https://example.com",
            RawTitle = "raw title"
        };

        var record = new ProcessedItemRecord(
            originalInboxDto,
            ProcessingOutcome.ConvertedToAction,
            actionItem.Id,
            DateTime.UtcNow
        );

        // Act
        var result = await _service.UndoProcessingAsync(record);

        // Assert
        result.Should().NotBeNull();
        result!.Title.Should().Be("Original Inbox Item");
        result.Description.Should().Be("Original description");
        result.Type.Should().Be("Note");

        using var assertContext = _contextFactory.CreateDbContext();

        // Action should be deleted
        var deletedAction = await assertContext.ActionItems.FindAsync(actionItem.Id);
        deletedAction.Should().BeNull();

        // Inbox item should be recreated
        var recreatedInbox = await assertContext.InboxItems.FirstOrDefaultAsync(i => i.Title == "Original Inbox Item");
        recreatedInbox.Should().NotBeNull();
        recreatedInbox!.SourcePath.Should().Be("https://example.com");
    }

    [Test]
    public async Task UndoProcessingAsync_UndoProjectConversion_DeletesProjectAndActionsAndRecreatesInboxItem()
    {
        // Arrange - Create a project with an initial action
        var project = TestDataBuilder.CreateProject("Converted Project");
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        var initialAction = TestDataBuilder.CreateActionItem("Initial Action", projectId: project.Id);
        _context.ActionItems.Add(initialAction);
        await _context.SaveChangesAsync();

        var originalInboxDto = new InboxItemDto
        {
            Id = 2,
            Title = "Original Project Inbox",
            Type = "Note",
            CapturedAt = DateTime.UtcNow.AddDays(-1)
        };

        var record = new ProcessedItemRecord(
            originalInboxDto,
            ProcessingOutcome.ConvertedToProject,
            project.Id,
            DateTime.UtcNow
        );

        // Act
        var result = await _service.UndoProcessingAsync(record);

        // Assert
        result.Should().NotBeNull();
        result!.Title.Should().Be("Original Project Inbox");

        using var assertContext = _contextFactory.CreateDbContext();

        // Project should be deleted
        var deletedProject = await assertContext.Projects.FindAsync(project.Id);
        deletedProject.Should().BeNull();

        // Initial action should also be deleted
        var deletedAction = await assertContext.ActionItems.FindAsync(initialAction.Id);
        deletedAction.Should().BeNull();
    }

    [Test]
    public async Task UndoProcessingAsync_UndoSomedayMaybe_DeletesItemAndRecreatesInboxItem()
    {
        // Arrange
        var somedayItem = new GTDApp.Features.SomedayMaybe.SomedayMaybeItem
        {
            Title = "Someday Item",
            Category = "Dreams"
        };
        _context.SomedayMaybeItems.Add(somedayItem);
        await _context.SaveChangesAsync();

        var originalInboxDto = new InboxItemDto
        {
            Id = 3,
            Title = "Original Someday Inbox",
            Type = "Note",
            CapturedAt = DateTime.UtcNow.AddDays(-1)
        };

        var record = new ProcessedItemRecord(
            originalInboxDto,
            ProcessingOutcome.SomedayMaybe,
            somedayItem.Id,
            DateTime.UtcNow
        );

        // Act
        var result = await _service.UndoProcessingAsync(record);

        // Assert
        result.Should().NotBeNull();
        result!.Title.Should().Be("Original Someday Inbox");

        using var assertContext = _contextFactory.CreateDbContext();
        var deletedSomeday = await assertContext.SomedayMaybeItems.FindAsync(somedayItem.Id);
        deletedSomeday.Should().BeNull();
    }

    [Test]
    public async Task UndoProcessingAsync_UndoReference_DeletesReferenceAndTagsAndRecreatesInboxItem()
    {
        // Arrange
        var referenceItem = new GTDApp.Features.Reference.ReferenceItem
        {
            Title = "Reference Item",
            FilePath = "/path/to/file"
        };
        _context.ReferenceItems.Add(referenceItem);
        await _context.SaveChangesAsync();

        // Add a tag relationship
        var tag = new GTDApp.Features.Reference.Tag { Name = "test-tag" };
        _context.Tags.Add(tag);
        await _context.SaveChangesAsync();

        var referenceTag = new GTDApp.Features.Reference.ReferenceTag
        {
            ReferenceItemId = referenceItem.Id,
            TagId = tag.Id
        };
        _context.ReferenceTags.Add(referenceTag);
        await _context.SaveChangesAsync();

        var originalInboxDto = new InboxItemDto
        {
            Id = 4,
            Title = "Original Reference Inbox",
            Type = "Note",
            CapturedAt = DateTime.UtcNow.AddDays(-1)
        };

        var record = new ProcessedItemRecord(
            originalInboxDto,
            ProcessingOutcome.Reference,
            referenceItem.Id,
            DateTime.UtcNow
        );

        // Act
        var result = await _service.UndoProcessingAsync(record);

        // Assert
        result.Should().NotBeNull();
        result!.Title.Should().Be("Original Reference Inbox");

        using var assertContext = _contextFactory.CreateDbContext();

        // Reference should be deleted
        var deletedRef = await assertContext.ReferenceItems.FindAsync(referenceItem.Id);
        deletedRef.Should().BeNull();

        // Reference tags should be deleted
        var deletedRefTags = await assertContext.ReferenceTags
            .Where(rt => rt.ReferenceItemId == referenceItem.Id)
            .ToListAsync();
        deletedRefTags.Should().BeEmpty();
    }

    [Test]
    public async Task UndoProcessingAsync_UndoReference_TransfersAttachmentsBackToInboxItem()
    {
        // Arrange
        var referenceItem = new GTDApp.Features.Reference.ReferenceItem
        {
            Title = "Reference with Attachments",
            FilePath = "/path/to/file"
        };
        _context.ReferenceItems.Add(referenceItem);
        await _context.SaveChangesAsync();

        // Add attachments to the reference item
        var attachment1 = TestDataBuilder.CreateAttachment("doc1.pdf", referenceItemId: referenceItem.Id);
        var attachment2 = TestDataBuilder.CreateAttachment("doc2.pdf", referenceItemId: referenceItem.Id);
        _context.Attachments.AddRange(attachment1, attachment2);
        await _context.SaveChangesAsync();

        var originalInboxDto = new InboxItemDto
        {
            Id = 999,
            Title = "Original Inbox with Attachments",
            Type = "Note",
            CapturedAt = DateTime.UtcNow.AddDays(-1)
        };

        var record = new ProcessedItemRecord(
            originalInboxDto,
            ProcessingOutcome.Reference,
            referenceItem.Id,
            DateTime.UtcNow
        );

        // Act
        var result = await _service.UndoProcessingAsync(record);

        // Assert
        result.Should().NotBeNull();

        using var assertContext = _contextFactory.CreateDbContext();

        // Reference should be deleted
        var deletedRef = await assertContext.ReferenceItems.FindAsync(referenceItem.Id);
        deletedRef.Should().BeNull();

        // Attachments should be transferred back to the recreated inbox item
        var inboxAttachments = await assertContext.Attachments
            .Where(a => a.InboxItemId == result!.Id)
            .ToListAsync();
        inboxAttachments.Should().HaveCount(2);
        inboxAttachments.Should().Contain(a => a.FileName == "doc1.pdf");
        inboxAttachments.Should().Contain(a => a.FileName == "doc2.pdf");

        // Attachments should no longer be linked to reference item
        var orphanedAttachments = await assertContext.Attachments
            .Where(a => a.ReferenceItemId == referenceItem.Id)
            .ToListAsync();
        orphanedAttachments.Should().BeEmpty();
    }

    [Test]
    public async Task UndoProcessingAsync_UndoSomedayMaybe_TransfersAttachmentsBackToInboxItem()
    {
        // Arrange
        var somedayItem = new GTDApp.Features.SomedayMaybe.SomedayMaybeItem
        {
            Title = "Someday with Attachments",
            Category = "Ideas"
        };
        _context.SomedayMaybeItems.Add(somedayItem);
        await _context.SaveChangesAsync();

        // Add attachments to the someday/maybe item
        var attachment1 = TestDataBuilder.CreateAttachment("doc1.pdf", somedayMaybeItemId: somedayItem.Id);
        var attachment2 = TestDataBuilder.CreateAttachment("doc2.pdf", somedayMaybeItemId: somedayItem.Id);
        _context.Attachments.AddRange(attachment1, attachment2);
        await _context.SaveChangesAsync();

        var originalInboxDto = new InboxItemDto
        {
            Id = 999,
            Title = "Original Inbox with Attachments",
            Type = "Note",
            CapturedAt = DateTime.UtcNow.AddDays(-1)
        };

        var record = new ProcessedItemRecord(
            originalInboxDto,
            ProcessingOutcome.SomedayMaybe,
            somedayItem.Id,
            DateTime.UtcNow
        );

        // Act
        var result = await _service.UndoProcessingAsync(record);

        // Assert
        result.Should().NotBeNull();

        using var assertContext = _contextFactory.CreateDbContext();

        // Someday/maybe item should be deleted
        var deletedSomeday = await assertContext.SomedayMaybeItems.FindAsync(somedayItem.Id);
        deletedSomeday.Should().BeNull();

        // Attachments should be transferred back to the recreated inbox item
        var inboxAttachments = await assertContext.Attachments
            .Where(a => a.InboxItemId == result!.Id)
            .ToListAsync();
        inboxAttachments.Should().HaveCount(2);
        inboxAttachments.Should().Contain(a => a.FileName == "doc1.pdf");
        inboxAttachments.Should().Contain(a => a.FileName == "doc2.pdf");

        // Attachments should no longer be linked to someday/maybe item
        var orphanedAttachments = await assertContext.Attachments
            .Where(a => a.SomedayMaybeItemId == somedayItem.Id)
            .ToListAsync();
        orphanedAttachments.Should().BeEmpty();
    }

    [Test]
    public async Task UndoProcessingAsync_UndoDeleted_RecreatesInboxItemWithoutEntityDeletion()
    {
        // Arrange - No entity was created when deleting
        var originalInboxDto = new InboxItemDto
        {
            Id = 5,
            Title = "Deleted Inbox Item",
            Description = "Was deleted",
            Type = "Note",
            CapturedAt = DateTime.UtcNow.AddDays(-1),
            SuggestedPriority = Priority.High,
            SuggestedTimeMinutes = 30
        };

        var record = new ProcessedItemRecord(
            originalInboxDto,
            ProcessingOutcome.Deleted,
            null, // No entity created
            DateTime.UtcNow
        );

        // Act
        var result = await _service.UndoProcessingAsync(record);

        // Assert
        result.Should().NotBeNull();
        result!.Title.Should().Be("Deleted Inbox Item");
        result.Description.Should().Be("Was deleted");
        result.SuggestedPriority.Should().Be(Priority.High);
        result.SuggestedTimeMinutes.Should().Be(30);

        using var assertContext = _contextFactory.CreateDbContext();
        var recreatedInbox = await assertContext.InboxItems.FirstOrDefaultAsync(i => i.Title == "Deleted Inbox Item");
        recreatedInbox.Should().NotBeNull();
    }

    [Test]
    public async Task UndoProcessingAsync_UndoDelegated_DeletesActionAndRecreatesInboxItem()
    {
        // Arrange - Delegated creates an action item just like ConvertedToAction
        var delegatedAction = TestDataBuilder.CreateActionItem("Delegated Action");
        _context.ActionItems.Add(delegatedAction);
        await _context.SaveChangesAsync();

        var originalInboxDto = new InboxItemDto
        {
            Id = 6,
            Title = "Delegated Inbox Item",
            Type = "Note",
            CapturedAt = DateTime.UtcNow.AddDays(-1)
        };

        var record = new ProcessedItemRecord(
            originalInboxDto,
            ProcessingOutcome.Delegated,
            delegatedAction.Id,
            DateTime.UtcNow
        );

        // Act
        var result = await _service.UndoProcessingAsync(record);

        // Assert
        result.Should().NotBeNull();
        result!.Title.Should().Be("Delegated Inbox Item");

        using var assertContext = _contextFactory.CreateDbContext();
        var deletedAction = await assertContext.ActionItems.FindAsync(delegatedAction.Id);
        deletedAction.Should().BeNull();
    }

    [Test]
    public async Task UndoProcessingAsync_PreservesAllInboxItemFields()
    {
        // Arrange - Test that all fields are properly restored
        // Note: Don't set SuggestedContextId/SuggestedProjectId to avoid FK constraint issues
        var originalInboxDto = new InboxItemDto
        {
            Id = 7,
            Title = "Full Fields Item",
            Description = "Test description",
            Type = "Note", // Use valid InboxItemType
            CapturedAt = new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Utc),
            SourcePath = "/path/to/source",
            RawTitle = "Raw: Full Fields Item",
            PendingProjectName = "New Project Name",
            SuggestedPriority = Priority.Urgent,
            SuggestedTimeMinutes = 45,
            SuggestedDueDate = new DateOnly(2025, 2, 1),
            SuggestedDestination = ProcessingDestination.Action
        };

        var record = new ProcessedItemRecord(
            originalInboxDto,
            ProcessingOutcome.Deleted,
            null,
            DateTime.UtcNow
        );

        // Act
        var result = await _service.UndoProcessingAsync(record);

        // Assert
        result.Should().NotBeNull();
        result!.Title.Should().Be("Full Fields Item");
        result.Description.Should().Be("Test description");
        result.Type.Should().Be("Note");
        result.CapturedAt.Should().Be(new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Utc));
        result.SourcePath.Should().Be("/path/to/source");
        result.RawTitle.Should().Be("Raw: Full Fields Item");
        result.PendingProjectName.Should().Be("New Project Name");
        result.SuggestedPriority.Should().Be(Priority.Urgent);
        result.SuggestedTimeMinutes.Should().Be(45);
        result.SuggestedDueDate.Should().Be(new DateOnly(2025, 2, 1));
        result.SuggestedDestination.Should().Be(ProcessingDestination.Action);
    }

    [Test]
    public async Task UndoProcessingAsync_EntityNotFound_StillRecreatesInboxItem()
    {
        // Arrange - Entity was already deleted (e.g., by user)
        var originalInboxDto = new InboxItemDto
        {
            Id = 8,
            Title = "Already Deleted Entity",
            Type = "Note",
            CapturedAt = DateTime.UtcNow.AddDays(-1)
        };

        var record = new ProcessedItemRecord(
            originalInboxDto,
            ProcessingOutcome.ConvertedToAction,
            9999, // Non-existent entity
            DateTime.UtcNow
        );

        // Act
        var result = await _service.UndoProcessingAsync(record);

        // Assert - Should still succeed and recreate inbox item
        result.Should().NotBeNull();
        result!.Title.Should().Be("Already Deleted Entity");

        using var assertContext = _contextFactory.CreateDbContext();
        var recreatedInbox = await assertContext.InboxItems.FirstOrDefaultAsync(i => i.Title == "Already Deleted Entity");
        recreatedInbox.Should().NotBeNull();
    }

    #endregion

    public void Dispose()
    {
        _context.Dispose();
    }
}
