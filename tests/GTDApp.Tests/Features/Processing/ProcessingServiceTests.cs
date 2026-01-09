using FluentValidation;
using GTDApp.Features.Actions;
using GTDApp.Features.Contexts;
using GTDApp.Features.Inbox;
using GTDApp.Features.Processing;
using GTDApp.Features.Projects;
using GTDApp.Shared;
using GTDApp.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GTDApp.Tests.Features.Processing;

/// <summary>
/// Unit tests for ProcessingService.
/// </summary>
public class ProcessingServiceTests : ServiceTestBase
{
    private Mock<ILogger<ProcessingService>> _loggerMock = null!;
    private Mock<IContextService> _contextServiceMock = null!;
    private Mock<IProjectService> _projectServiceMock = null!;
    private IInboxService _inboxService = null!;
    private IValidator<ActionItemDto> _actionValidator = null!;
    private ProcessingService _service = null!;

    [Before(Test)]
    public void SetUpMocks()
    {
        _loggerMock = new Mock<ILogger<ProcessingService>>();
        _contextServiceMock = new Mock<IContextService>();
        _projectServiceMock = new Mock<IProjectService>();

        // Setup mock returns for empty lists (no contexts/projects by default)
        _contextServiceMock.Setup(x => x.GetActiveContextsAsync())
            .ReturnsAsync(new List<ContextDto>());
        _projectServiceMock.Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<ProjectDto>());

        _inboxService = new InboxService(
            ContextFactory,
            new InboxParserService(),
            _contextServiceMock.Object,
            _projectServiceMock.Object,
            Mock.Of<ILogger<InboxService>>());
        _actionValidator = new ActionItemDtoValidator();
        _service = new ProcessingService(ContextFactory, _inboxService, _actionValidator, _loggerMock.Object);
    }

    [Test]
    public async Task ConvertToActionAsync_SuccessfullyConvertsAndDeletesInboxItem()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Test Item");
        inboxItem.SourcePath = "https://example.com/source";
        inboxItem.ExternalId = "ext-123";
        inboxItem.ExternalSource = "TestSource";
        Context.InboxItems.Add(inboxItem);
        await Context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateConvertToActionDto(inboxItem.Id, "New Action");

        // Act
        var result = await _service.ConvertToActionAsync(dto);

        // Assert
        result.Success.Should().BeTrue();
        result.Outcome.Should().Be(ProcessingOutcome.ConvertedToAction);
        result.ResultingEntityId.Should().NotBeNull();

        // Use a fresh context to verify database state
        using var assertContext = ContextFactory.CreateDbContext();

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
        var dto = TestDataBuilder.CreateConvertToActionDto(Guid.NewGuid(), "New Action");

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
        Context.InboxItems.Add(inboxItem);
        await Context.SaveChangesAsync();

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
        Context.InboxItems.Add(inboxItem);
        await Context.SaveChangesAsync();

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
        Context.InboxItems.Add(inboxItem);
        await Context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateConvertToProjectDto(inboxItem.Id, "New Project");

        // Act
        var result = await _service.ConvertToProjectAsync(dto);

        // Assert
        result.Success.Should().BeTrue();
        result.Outcome.Should().Be(ProcessingOutcome.ConvertedToProject);
        result.ResultingEntityId.Should().NotBeNull();

        using var assertContext = ContextFactory.CreateDbContext();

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
        Context.InboxItems.Add(inboxItem);
        await Context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateConvertToProjectDto(inboxItem.Id, "New Project");
        dto.InitialActionTitle = "First Action";

        // Act
        var result = await _service.ConvertToProjectAsync(dto);

        // Assert
        result.Success.Should().BeTrue();

        using var assertContext = ContextFactory.CreateDbContext();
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
        var dto = TestDataBuilder.CreateConvertToProjectDto(Guid.NewGuid(), "New Project");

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
        Context.InboxItems.Add(inboxItem);
        await Context.SaveChangesAsync();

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

        using var assertContext = ContextFactory.CreateDbContext();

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
        Context.InboxItems.Add(inboxItem);
        await Context.SaveChangesAsync();

        var attachment1 = TestDataBuilder.CreateAttachment("doc1.pdf", inboxItemId: inboxItem.Id);
        var attachment2 = TestDataBuilder.CreateAttachment("doc2.pdf", inboxItemId: inboxItem.Id);
        Context.Attachments.AddRange(attachment1, attachment2);
        await Context.SaveChangesAsync();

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

        using var assertContext = ContextFactory.CreateDbContext();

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
        Context.InboxItems.Add(inboxItem);
        await Context.SaveChangesAsync();

        // Use unique tag names to avoid contention with parallel tests on Tags unique constraint
        var testId = Guid.NewGuid().ToString("N")[..8];
        var dto = new ConvertToReferenceDto
        {
            InboxItemId = inboxItem.Id,
            Title = "Reference Item",
            Description = "Description",
            FilePath = "/new/path",
            Tags = new List<string> { $"tag1-{testId}", $"tag2-{testId}" }
        };

        // Act
        var result = await _service.ConvertToReferenceAsync(dto);

        // Assert
        result.Success.Should().BeTrue();
        result.Outcome.Should().Be(ProcessingOutcome.Reference);
        result.ResultingEntityId.Should().NotBeNull();

        using var assertContext = ContextFactory.CreateDbContext();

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
        Context.InboxItems.Add(inboxItem);
        await Context.SaveChangesAsync();

        // Use unique tag names to avoid contention with parallel tests on Tags unique constraint
        var testId = Guid.NewGuid().ToString("N")[..8];
        var tag1Name = $"tag1-{testId}";
        var tag2Name = $"tag2-{testId}";
        var dto = new ConvertToReferenceDto
        {
            InboxItemId = inboxItem.Id,
            Title = "Reference Item",
            Tags = new List<string> { tag1Name, tag2Name }
        };

        // Act
        var result = await _service.ConvertToReferenceAsync(dto);

        // Assert
        result.Success.Should().BeTrue();

        using var assertContext = ContextFactory.CreateDbContext();
        var referenceItem = await assertContext.ReferenceItems.FindAsync(result.ResultingEntityId);
        var tags = await assertContext.Tags.Where(t => t.Name == tag1Name || t.Name == tag2Name).ToListAsync();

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
        Context.InboxItems.Add(inboxItem);
        await Context.SaveChangesAsync();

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

        using var assertContext = ContextFactory.CreateDbContext();
        var referenceItem = await assertContext.ReferenceItems.FindAsync(result.ResultingEntityId);
        referenceItem!.FilePath.Should().Be("/original/path");
    }

    [Test]
    public async Task ConvertToReferenceAsync_TransfersAttachmentsToReferenceItem()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem("Item with attachments");
        Context.InboxItems.Add(inboxItem);
        await Context.SaveChangesAsync();

        var attachment1 = TestDataBuilder.CreateAttachment("doc1.pdf", inboxItemId: inboxItem.Id);
        var attachment2 = TestDataBuilder.CreateAttachment("doc2.pdf", inboxItemId: inboxItem.Id);
        Context.Attachments.AddRange(attachment1, attachment2);
        await Context.SaveChangesAsync();

        var dto = new ConvertToReferenceDto
        {
            InboxItemId = inboxItem.Id,
            Title = "Reference with attachments"
        };

        // Act
        var result = await _service.ConvertToReferenceAsync(dto);

        // Assert
        result.Success.Should().BeTrue();

        using var assertContext = ContextFactory.CreateDbContext();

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
        Context.InboxItems.Add(inboxItem);
        await Context.SaveChangesAsync();

        // Act
        var result = await _service.DeleteInboxItemAsync(inboxItem.Id);

        // Assert
        result.Success.Should().BeTrue();
        result.Outcome.Should().Be(ProcessingOutcome.Deleted);

        using var assertContext = ContextFactory.CreateDbContext();
        var deletedInboxItem = await assertContext.InboxItems.FindAsync(inboxItem.Id);
        deletedInboxItem.Should().BeNull();
    }

    [Test]
    public async Task DeleteInboxItemAsync_ReturnsErrorWhenInboxItemNotFound()
    {
        // Act
        var result = await _service.DeleteInboxItemAsync(Guid.NewGuid());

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
        Context.InboxItems.Add(inboxItem);
        await Context.SaveChangesAsync();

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
        Context.InboxItems.Add(inboxItem);
        await Context.SaveChangesAsync();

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
        Context.InboxItems.Add(inboxItem);
        await Context.SaveChangesAsync();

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
        Context.InboxItems.Add(inboxItem);
        await Context.SaveChangesAsync();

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
        Context.ActionItems.Add(actionItem);
        await Context.SaveChangesAsync();

        var originalInboxDto = new InboxItemDto
        {
            Id = Guid.NewGuid(),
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

        using var assertContext = ContextFactory.CreateDbContext();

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
        Context.Projects.Add(project);
        await Context.SaveChangesAsync();

        var initialAction = TestDataBuilder.CreateActionItem("Initial Action", projectId: project.Id);
        Context.ActionItems.Add(initialAction);
        await Context.SaveChangesAsync();

        var originalInboxDto = new InboxItemDto
        {
            Id = Guid.NewGuid(),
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

        using var assertContext = ContextFactory.CreateDbContext();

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
        Context.SomedayMaybeItems.Add(somedayItem);
        await Context.SaveChangesAsync();

        var originalInboxDto = new InboxItemDto
        {
            Id = Guid.NewGuid(),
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

        using var assertContext = ContextFactory.CreateDbContext();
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
        Context.ReferenceItems.Add(referenceItem);
        await Context.SaveChangesAsync();

        // Add a tag relationship
        var tag = new GTDApp.Features.Reference.Tag { Name = "test-tag" };
        Context.Tags.Add(tag);
        await Context.SaveChangesAsync();

        var referenceTag = new GTDApp.Features.Reference.ReferenceTag
        {
            ReferenceItemId = referenceItem.Id,
            TagId = tag.Id
        };
        Context.ReferenceTags.Add(referenceTag);
        await Context.SaveChangesAsync();

        var originalInboxDto = new InboxItemDto
        {
            Id = Guid.NewGuid(),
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

        using var assertContext = ContextFactory.CreateDbContext();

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
        Context.ReferenceItems.Add(referenceItem);
        await Context.SaveChangesAsync();

        // Add attachments to the reference item
        var attachment1 = TestDataBuilder.CreateAttachment("doc1.pdf", referenceItemId: referenceItem.Id);
        var attachment2 = TestDataBuilder.CreateAttachment("doc2.pdf", referenceItemId: referenceItem.Id);
        Context.Attachments.AddRange(attachment1, attachment2);
        await Context.SaveChangesAsync();

        var originalInboxDto = new InboxItemDto
        {
            Id = Guid.NewGuid(),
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

        using var assertContext = ContextFactory.CreateDbContext();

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
        Context.SomedayMaybeItems.Add(somedayItem);
        await Context.SaveChangesAsync();

        // Add attachments to the someday/maybe item
        var attachment1 = TestDataBuilder.CreateAttachment("doc1.pdf", somedayMaybeItemId: somedayItem.Id);
        var attachment2 = TestDataBuilder.CreateAttachment("doc2.pdf", somedayMaybeItemId: somedayItem.Id);
        Context.Attachments.AddRange(attachment1, attachment2);
        await Context.SaveChangesAsync();

        var originalInboxDto = new InboxItemDto
        {
            Id = Guid.NewGuid(),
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

        using var assertContext = ContextFactory.CreateDbContext();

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
            Id = Guid.NewGuid(),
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

        using var assertContext = ContextFactory.CreateDbContext();
        var recreatedInbox = await assertContext.InboxItems.FirstOrDefaultAsync(i => i.Title == "Deleted Inbox Item");
        recreatedInbox.Should().NotBeNull();
    }

    [Test]
    public async Task UndoProcessingAsync_UndoDelegated_DeletesActionAndRecreatesInboxItem()
    {
        // Arrange - Delegated creates an action item just like ConvertedToAction
        var delegatedAction = TestDataBuilder.CreateActionItem("Delegated Action");
        Context.ActionItems.Add(delegatedAction);
        await Context.SaveChangesAsync();

        var originalInboxDto = new InboxItemDto
        {
            Id = Guid.NewGuid(),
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

        using var assertContext = ContextFactory.CreateDbContext();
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
            Id = Guid.NewGuid(),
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
            Id = Guid.NewGuid(),
            Title = "Already Deleted Entity",
            Type = "Note",
            CapturedAt = DateTime.UtcNow.AddDays(-1)
        };

        var record = new ProcessedItemRecord(
            originalInboxDto,
            ProcessingOutcome.ConvertedToAction,
            Guid.NewGuid(), // Non-existent entity
            DateTime.UtcNow
        );

        // Act
        var result = await _service.UndoProcessingAsync(record);

        // Assert - Should still succeed and recreate inbox item
        result.Should().NotBeNull();
        result!.Title.Should().Be("Already Deleted Entity");

        using var assertContext = ContextFactory.CreateDbContext();
        var recreatedInbox = await assertContext.InboxItems.FirstOrDefaultAsync(i => i.Title == "Already Deleted Entity");
        recreatedInbox.Should().NotBeNull();
    }

    #endregion
}
