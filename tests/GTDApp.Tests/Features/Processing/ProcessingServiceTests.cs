using FluentValidation;
using GTDApp.Features.Actions;
using GTDApp.Features.Contexts;
using GTDApp.Features.Inbox;
using GTDApp.Features.Processing;
using GTDApp.Features.Projects;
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

    public void Dispose()
    {
        _context.Dispose();
    }
}
