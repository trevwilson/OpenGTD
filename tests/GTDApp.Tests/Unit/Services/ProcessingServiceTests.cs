using GTDApp.Application.DTOs;
using GTDApp.Domain.Entities;
using GTDApp.Domain.Enums;
using GTDApp.Infrastructure.Persistence;
using GTDApp.Infrastructure.Services;
using GTDApp.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace GTDApp.Tests.Unit.Services;

/// <summary>
/// Unit tests for ProcessingService.
/// </summary>
public class ProcessingServiceTests : IDisposable
{
    private readonly GTDDbContext _context;
    private readonly Mock<ILogger<ProcessingService>> _loggerMock;
    private readonly ProcessingService _service;

    private readonly string _databaseName;
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;

    public ProcessingServiceTests()
    {
        _databaseName = Guid.NewGuid().ToString();
        _context = TestDbContextFactory.CreateInMemoryContext(_databaseName);
        _contextFactory = TestDbContextFactory.CreateFactory(_context, _databaseName);
        _loggerMock = new Mock<ILogger<ProcessingService>>();
        _service = new ProcessingService(_contextFactory, _loggerMock.Object);
    }

    [Fact]
    public async Task ConvertToActionAsync_SuccessfullyConvertsInboxItem()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem(1, "Test Item", isProcessed: false);
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateConvertToActionDto(1, "New Action", contextId: 1);

        // Act
        var result = await _service.ConvertToActionAsync(dto);

        // Assert
        result.Success.Should().BeTrue();
        result.Outcome.Should().Be(ProcessingOutcome.ConvertedToAction);
        result.ResultingEntityId.Should().NotBeNull();

        // Use a fresh context to verify database state (matches production behavior)
        using var assertContext = _contextFactory.CreateDbContext();
        var actionItem = await assertContext.ActionItems.FindAsync(result.ResultingEntityId);
        actionItem.Should().NotBeNull();
        actionItem!.Title.Should().Be("New Action");
        actionItem.Status.Should().Be(ActionItemStatus.Active);

        var updatedInboxItem = await assertContext.InboxItems.FindAsync(1);
        updatedInboxItem!.IsProcessed.Should().BeTrue();
        updatedInboxItem.ProcessingOutcome.Should().Be(ProcessingOutcome.ConvertedToAction);
    }

    [Fact]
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

    [Fact]
    public async Task ConvertToActionAsync_ReturnsErrorWhenAlreadyProcessed()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem(1, "Test Item", isProcessed: true);
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateConvertToActionDto(1, "New Action");

        // Act
        var result = await _service.ConvertToActionAsync(dto);

        // Assert
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Inbox item has already been processed");
    }

    [Fact]
    public async Task ConvertToProjectAsync_SuccessfullyConvertsInboxItem()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem(1, "Test Item", isProcessed: false);
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateConvertToProjectDto(1, "New Project");

        // Act
        var result = await _service.ConvertToProjectAsync(dto);

        // Assert
        result.Success.Should().BeTrue();
        result.Outcome.Should().Be(ProcessingOutcome.ConvertedToProject);
        result.ResultingEntityId.Should().NotBeNull();

        // Clear change tracker to force querying the database instead of returning tracked entity
        _context.ChangeTracker.Clear();
        var project = await _context.Projects.FindAsync(result.ResultingEntityId);
        project.Should().NotBeNull();
        project!.Title.Should().Be("New Project");
        project.Status.Should().Be(ProjectStatus.Active);

        var updatedInboxItem = await _context.InboxItems.FindAsync(1);
        updatedInboxItem!.IsProcessed.Should().BeTrue();
        updatedInboxItem.ProcessingOutcome.Should().Be(ProcessingOutcome.ConvertedToProject);
    }

    [Fact]
    public async Task ConvertToProjectAsync_CreatesInitialActionWhenProvided()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem(1, "Test Item", isProcessed: false);
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = TestDataBuilder.CreateConvertToProjectDto(1, "New Project");
        dto.InitialActionTitle = "First Action";

        // Act
        var result = await _service.ConvertToProjectAsync(dto);

        // Assert
        result.Success.Should().BeTrue();
        
        var project = await _context.Projects.FindAsync(result.ResultingEntityId);
        var initialAction = await _context.ActionItems
            .FirstOrDefaultAsync(a => a.ProjectId == project!.Id);
        
        initialAction.Should().NotBeNull();
        initialAction!.Title.Should().Be("First Action");
        initialAction.IsNextAction.Should().BeTrue();
    }

    [Fact]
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

    [Fact]
    public async Task ConvertToSomedayMaybeAsync_SuccessfullyConvertsInboxItem()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem(1, "Test Item", isProcessed: false);
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = new ConvertToSomedayMaybeDto
        {
            InboxItemId = 1,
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

        // Use a fresh context to verify database state (matches production behavior)
        using var assertContext = _contextFactory.CreateDbContext();
        var somedayItem = await assertContext.SomedayMaybeItems.FindAsync(result.ResultingEntityId);
        somedayItem.Should().NotBeNull();
        somedayItem!.Title.Should().Be("Someday Item");
        somedayItem.Category.Should().Be("Category");

        var updatedInboxItem = await assertContext.InboxItems.FindAsync(1);
        updatedInboxItem!.IsProcessed.Should().BeTrue();
        updatedInboxItem.ProcessingOutcome.Should().Be(ProcessingOutcome.SomedayMaybe);
    }

    [Fact]
    public async Task ConvertToReferenceAsync_SuccessfullyConvertsInboxItem()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem(1, "Test Item", isProcessed: false);
        inboxItem.SourcePath = "/path/to/file";
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = new ConvertToReferenceDto
        {
            InboxItemId = 1,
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

        // Use a fresh context to verify database state (matches production behavior)
        using var assertContext = _contextFactory.CreateDbContext();
        var referenceItem = await assertContext.ReferenceItems.FindAsync(result.ResultingEntityId);
        referenceItem.Should().NotBeNull();
        referenceItem!.Title.Should().Be("Reference Item");
        referenceItem.FilePath.Should().Be("/new/path");

        var updatedInboxItem = await assertContext.InboxItems.FindAsync(1);
        updatedInboxItem!.IsProcessed.Should().BeTrue();
        updatedInboxItem.ProcessingOutcome.Should().Be(ProcessingOutcome.Reference);
    }

    [Fact]
    public async Task ConvertToReferenceAsync_CreatesTagsWhenProvided()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem(1, "Test Item", isProcessed: false);
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = new ConvertToReferenceDto
        {
            InboxItemId = 1,
            Title = "Reference Item",
            Tags = new List<string> { "tag1", "tag2" }
        };

        // Act
        var result = await _service.ConvertToReferenceAsync(dto);

        // Assert
        result.Success.Should().BeTrue();
        
        // Use a fresh context to verify database state (matches production behavior)
        using var assertContext = _contextFactory.CreateDbContext();
        var referenceItem = await assertContext.ReferenceItems.FindAsync(result.ResultingEntityId);
        var tags = await assertContext.Tags.Where(t => t.Name == "tag1" || t.Name == "tag2").ToListAsync();
        
        tags.Should().HaveCount(2);
        
        var referenceTags = await assertContext.ReferenceTags
            .Where(rt => rt.ReferenceItemId == referenceItem!.Id)
            .ToListAsync();
        
        referenceTags.Should().HaveCount(2);
    }

    [Fact]
    public async Task ConvertToReferenceAsync_UsesInboxItemSourcePathWhenFilePathNotProvided()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem(1, "Test Item", isProcessed: false);
        inboxItem.SourcePath = "/original/path";
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        var dto = new ConvertToReferenceDto
        {
            InboxItemId = 1,
            Title = "Reference Item",
            FilePath = null
        };

        // Act
        var result = await _service.ConvertToReferenceAsync(dto);

        // Assert
        result.Success.Should().BeTrue();
        
        // Use a fresh context to verify database state (matches production behavior)
        using var assertContext = _contextFactory.CreateDbContext();
        var referenceItem = await assertContext.ReferenceItems.FindAsync(result.ResultingEntityId);
        referenceItem!.FilePath.Should().Be("/original/path");
    }

    [Fact]
    public async Task DeleteInboxItemAsync_SuccessfullyMarksItemAsDeleted()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem(1, "Test Item", isProcessed: false);
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.DeleteInboxItemAsync(1);

        // Assert
        result.Success.Should().BeTrue();
        result.Outcome.Should().Be(ProcessingOutcome.Deleted);

        // Use a fresh context to verify database state (matches production behavior)
        using var assertContext = _contextFactory.CreateDbContext();
        var updatedInboxItem = await assertContext.InboxItems.FindAsync(1);
        updatedInboxItem!.IsProcessed.Should().BeTrue();
        updatedInboxItem.ProcessingOutcome.Should().Be(ProcessingOutcome.Deleted);
    }

    [Fact]
    public async Task DeleteInboxItemAsync_ReturnsErrorWhenInboxItemNotFound()
    {
        // Act
        var result = await _service.DeleteInboxItemAsync(999);

        // Assert
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Inbox item not found");
    }

    [Fact]
    public async Task DeleteInboxItemAsync_ReturnsErrorWhenAlreadyProcessed()
    {
        // Arrange
        var inboxItem = TestDataBuilder.CreateInboxItem(1, "Test Item", isProcessed: true);
        _context.InboxItems.Add(inboxItem);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.DeleteInboxItemAsync(1);

        // Assert
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Inbox item has already been processed");
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}

