using GTDApp.Application.Common.Exceptions;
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
/// Unit tests for ActionService.
/// </summary>
public class ActionServiceTests : IDisposable
{
    private readonly string _databaseName;
    private readonly GTDDbContext _context;
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly Mock<ILogger<ActionService>> _loggerMock;
    private readonly ActionService _service;

    public ActionServiceTests()
    {
        _databaseName = Guid.NewGuid().ToString();
        _context = TestDbContextFactory.CreateInMemoryContext(_databaseName);
        _contextFactory = TestDbContextFactory.CreateFactory(_context, _databaseName);
        _loggerMock = new Mock<ILogger<ActionService>>();
        _service = new ActionService(_contextFactory, _loggerMock.Object);
    }

    [Fact]
    public async Task GetNextActionsAsync_ReturnsOnlyActiveItems()
    {
        // Arrange
        var activeAction = TestDataBuilder.CreateActionItem(1, "Active Action", ActionItemStatus.Active, isNextAction: true);
        var completedAction = TestDataBuilder.CreateActionItem(2, "Completed Action", ActionItemStatus.Completed, isNextAction: true);
        var waitingAction = TestDataBuilder.CreateActionItem(3, "Waiting Action", ActionItemStatus.Waiting, isNextAction: true);

        _context.ActionItems.AddRange(activeAction, completedAction, waitingAction);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetNextActionsAsync();

        // Assert
        result.Should().HaveCount(1);
        result.Should().OnlyContain(a => a.Status == ActionItemStatus.Active);
        result[0].Title.Should().Be("Active Action");
    }

    [Fact]
    public async Task GetNextActionsAsync_RespectsStartDates()
    {
        // Arrange
        var availableAction = TestDataBuilder.CreateActionItem(1, "Available Now", isNextAction: true);
        availableAction.StartDate = DateTime.UtcNow.AddDays(-1);

        var futureAction = TestDataBuilder.CreateActionItem(2, "Future Action", isNextAction: true);
        futureAction.StartDate = DateTime.UtcNow.AddDays(1);

        var noStartDateAction = TestDataBuilder.CreateActionItem(3, "No Start Date", isNextAction: true);

        _context.ActionItems.AddRange(availableAction, futureAction, noStartDateAction);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetNextActionsAsync();

        // Assert
        result.Should().HaveCount(2);
        result.Should().NotContain(a => a.Title == "Future Action");
        result.Should().Contain(a => a.Title == "Available Now");
        result.Should().Contain(a => a.Title == "No Start Date");
    }

    [Fact]
    public async Task GetNextActionsAsync_FiltersByContext()
    {
        // Arrange
        var context1 = TestDataBuilder.CreateContext(1, "@computer");
        var context2 = TestDataBuilder.CreateContext(2, "@phone");
        _context.Contexts.AddRange(context1, context2);

        var action1 = TestDataBuilder.CreateActionItem(1, "Computer Action", contextId: 1, isNextAction: true);
        var action2 = TestDataBuilder.CreateActionItem(2, "Phone Action", contextId: 2, isNextAction: true);
        var action3 = TestDataBuilder.CreateActionItem(3, "No Context Action", isNextAction: true);

        _context.ActionItems.AddRange(action1, action2, action3);
        await _context.SaveChangesAsync();

        var filter = new ActionFilterDto { ContextId = 1 };

        // Act
        var result = await _service.GetNextActionsAsync(filter);

        // Assert
        result.Should().HaveCount(1);
        result[0].Title.Should().Be("Computer Action");
        result[0].ContextId.Should().Be(1);
    }

    [Fact]
    public async Task GetNextActionsAsync_FiltersByEnergyLevel()
    {
        // Arrange
        var action1 = TestDataBuilder.CreateActionItem(1, "High Energy", isNextAction: true);
        action1.EnergyLevel = EnergyLevel.High;

        var action2 = TestDataBuilder.CreateActionItem(2, "Low Energy", isNextAction: true);
        action2.EnergyLevel = EnergyLevel.Low;

        var action3 = TestDataBuilder.CreateActionItem(3, "No Energy", isNextAction: true);

        _context.ActionItems.AddRange(action1, action2, action3);
        await _context.SaveChangesAsync();

        var filter = new ActionFilterDto { EnergyLevel = EnergyLevel.Low };

        // Act
        var result = await _service.GetNextActionsAsync(filter);

        // Assert
        result.Should().HaveCount(1);
        result[0].Title.Should().Be("Low Energy");
        result[0].EnergyLevel.Should().Be(EnergyLevel.Low);
    }

    [Fact]
    public async Task GetNextActionsAsync_FiltersByMaxEstimatedMinutes()
    {
        // Arrange
        var action1 = TestDataBuilder.CreateActionItem(1, "Quick 15 min", isNextAction: true);
        action1.EstimatedMinutes = 15;

        var action2 = TestDataBuilder.CreateActionItem(2, "Long 60 min", isNextAction: true);
        action2.EstimatedMinutes = 60;

        var action3 = TestDataBuilder.CreateActionItem(3, "No estimate", isNextAction: true);

        _context.ActionItems.AddRange(action1, action2, action3);
        await _context.SaveChangesAsync();

        var filter = new ActionFilterDto { MaxEstimatedMinutes = 30 };

        // Act
        var result = await _service.GetNextActionsAsync(filter);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(a => a.Title == "Quick 15 min");
        result.Should().Contain(a => a.Title == "No estimate");
        result.Should().NotContain(a => a.Title == "Long 60 min");
    }

    [Fact]
    public async Task GetNextActionsAsync_FiltersByIsNextAction()
    {
        // Arrange
        var nextAction = TestDataBuilder.CreateActionItem(1, "Next Action", isNextAction: true);
        var regularAction = TestDataBuilder.CreateActionItem(2, "Regular Action", isNextAction: false);

        _context.ActionItems.AddRange(nextAction, regularAction);
        await _context.SaveChangesAsync();

        var filter = new ActionFilterDto { IsNextAction = true };

        // Act
        var result = await _service.GetNextActionsAsync(filter);

        // Assert
        result.Should().HaveCount(1);
        result[0].Title.Should().Be("Next Action");
        result[0].IsNextAction.Should().BeTrue();
    }

    [Fact]
    public async Task GetNextActionsAsync_FiltersByHasDeadline()
    {
        // Arrange
        var actionWithDeadline = TestDataBuilder.CreateActionItem(1, "Has Deadline", isNextAction: true);
        actionWithDeadline.Deadline = DateTime.UtcNow.AddDays(3);

        var actionWithoutDeadline = TestDataBuilder.CreateActionItem(2, "No Deadline", isNextAction: true);

        _context.ActionItems.AddRange(actionWithDeadline, actionWithoutDeadline);
        await _context.SaveChangesAsync();

        var filter = new ActionFilterDto { HasDeadline = true };

        // Act
        var result = await _service.GetNextActionsAsync(filter);

        // Assert
        result.Should().HaveCount(1);
        result[0].Title.Should().Be("Has Deadline");
        result[0].Deadline.Should().NotBeNull();
    }

    [Fact]
    public async Task GetNextActionsAsync_OrdersByDeadlineFirst()
    {
        // Arrange
        var urgentAction = TestDataBuilder.CreateActionItem(1, "Urgent - Due Today", isNextAction: true);
        urgentAction.Deadline = DateTime.UtcNow.AddHours(6);
        urgentAction.Priority = Priority.Low;

        var importantAction = TestDataBuilder.CreateActionItem(2, "Important - High Priority", isNextAction: true);
        importantAction.Priority = Priority.High;

        var laterAction = TestDataBuilder.CreateActionItem(3, "Later - Due Next Week", isNextAction: true);
        laterAction.Deadline = DateTime.UtcNow.AddDays(7);

        _context.ActionItems.AddRange(importantAction, laterAction, urgentAction);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetNextActionsAsync();

        // Assert
        result.Should().HaveCount(3);
        result[0].Title.Should().Be("Urgent - Due Today");
        result[1].Title.Should().Be("Later - Due Next Week");
        result[2].Title.Should().Be("Important - High Priority");
    }

    [Fact]
    public async Task GetNextActionsAsync_IncludesContextAndProjectNames()
    {
        // Arrange
        var context = TestDataBuilder.CreateContext(1, "@computer");
        var project = new Project
        {
            Id = 1,
            Title = "Test Project",
            Status = ProjectStatus.Active,
            Priority = Priority.Normal,
            CreatedAt = DateTime.UtcNow
        };

        _context.Contexts.Add(context);
        _context.Projects.Add(project);

        var action = TestDataBuilder.CreateActionItem(1, "Test Action", contextId: 1, projectId: 1, isNextAction: true);
        _context.ActionItems.Add(action);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetNextActionsAsync();

        // Assert
        result.Should().HaveCount(1);
        result[0].ContextName.Should().Be("@computer");
        result[0].ProjectTitle.Should().Be("Test Project");
    }

    [Fact]
    public async Task GetNextActionsAsync_FiltersByPriority()
    {
        // Arrange
        var highPriorityAction = TestDataBuilder.CreateActionItem(1, "High Priority", isNextAction: true);
        highPriorityAction.Priority = Priority.High;

        var lowPriorityAction = TestDataBuilder.CreateActionItem(2, "Low Priority", isNextAction: true);
        lowPriorityAction.Priority = Priority.Low;

        _context.ActionItems.AddRange(highPriorityAction, lowPriorityAction);
        await _context.SaveChangesAsync();

        var filter = new ActionFilterDto { Priority = Priority.High };

        // Act
        var result = await _service.GetNextActionsAsync(filter);

        // Assert
        result.Should().HaveCount(1);
        result[0].Priority.Should().Be(Priority.High);
    }

    [Fact]
    public async Task GetNextActionsAsync_FiltersByProjectId()
    {
        // Arrange
        var project1 = TestDataBuilder.CreateProject(1, "Project 1");
        var project2 = TestDataBuilder.CreateProject(2, "Project 2");
        _context.Projects.AddRange(project1, project2);

        var action1 = TestDataBuilder.CreateActionItem(1, "Action 1", projectId: 1, isNextAction: true);
        var action2 = TestDataBuilder.CreateActionItem(2, "Action 2", projectId: 2, isNextAction: true);
        var action3 = TestDataBuilder.CreateActionItem(3, "Action 3", isNextAction: true);

        _context.ActionItems.AddRange(action1, action2, action3);
        await _context.SaveChangesAsync();

        var filter = new ActionFilterDto { ProjectId = 1 };

        // Act
        var result = await _service.GetNextActionsAsync(filter);

        // Assert
        result.Should().HaveCount(1);
        result[0].ProjectId.Should().Be(1);
        result[0].Title.Should().Be("Action 1");
    }

    [Fact]
    public async Task GetAllActionsAsync_RespectsStatusFilter()
    {
        // Arrange
        var activeAction = TestDataBuilder.CreateActionItem(1, "Active", ActionItemStatus.Active);
        var completedAction = TestDataBuilder.CreateActionItem(2, "Completed", ActionItemStatus.Completed);
        var waitingAction = TestDataBuilder.CreateActionItem(3, "Waiting", ActionItemStatus.Waiting);

        _context.ActionItems.AddRange(activeAction, completedAction, waitingAction);
        await _context.SaveChangesAsync();

        var filter = new ActionFilterDto { Status = ActionItemStatus.Completed };

        // Act
        var result = await _service.GetAllActionsAsync(filter);

        // Assert
        result.Should().HaveCount(1);
        result[0].Status.Should().Be(ActionItemStatus.Completed);
    }

    [Fact]
    public async Task GetAllActionsAsync_DefaultsToActiveWhenNoStatusFilter()
    {
        // Arrange
        var activeAction = TestDataBuilder.CreateActionItem(1, "Active", ActionItemStatus.Active);
        var completedAction = TestDataBuilder.CreateActionItem(2, "Completed", ActionItemStatus.Completed);

        _context.ActionItems.AddRange(activeAction, completedAction);
        await _context.SaveChangesAsync();

        var filter = new ActionFilterDto();

        // Act
        var result = await _service.GetAllActionsAsync(filter);

        // Assert
        result.Should().HaveCount(1);
        result[0].Status.Should().Be(ActionItemStatus.Active);
    }

    [Fact]
    public async Task GetAllActionsAsync_DoesNotRespectStartDatesForNonActiveStatus()
    {
        // Arrange
        var futureAction = TestDataBuilder.CreateActionItem(1, "Future", ActionItemStatus.Completed);
        futureAction.StartDate = DateTime.UtcNow.AddDays(10);

        _context.ActionItems.Add(futureAction);
        await _context.SaveChangesAsync();

        var filter = new ActionFilterDto { Status = ActionItemStatus.Completed };

        // Act
        var result = await _service.GetAllActionsAsync(filter);

        // Assert
        result.Should().HaveCount(1);
        result[0].Title.Should().Be("Future");
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsActionWhenExists()
    {
        // Arrange
        var action = TestDataBuilder.CreateActionItem(1, "Test Action");
        _context.ActionItems.Add(action);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByIdAsync(1);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(1);
        result.Title.Should().Be("Test Action");
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNullWhenNotExists()
    {
        // Act
        var result = await _service.GetByIdAsync(999);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_UpdatesActionSuccessfully()
    {
        // Arrange
        var action = TestDataBuilder.CreateActionItem(1, "Original Title");
        _context.ActionItems.Add(action);
        await _context.SaveChangesAsync();

        var updateDto = new ActionItemDto
        {
            Id = 1,
            Title = "Updated Title",
            Description = "Updated Description",
            Priority = Priority.High,
            Status = ActionItemStatus.Active,
            IsNextAction = true
        };

        // Act
        var result = await _service.UpdateAsync(1, updateDto);

        // Assert
        result.Should().NotBeNull();
        result.Title.Should().Be("Updated Title");
        result.Description.Should().Be("Updated Description");
        result.Priority.Should().Be(Priority.High);
        result.IsNextAction.Should().BeTrue();

        // Use a fresh context to verify database state (matches production behavior)
        using var assertContext = _contextFactory.CreateDbContext();
        var savedAction = await assertContext.ActionItems.FindAsync(1);
        savedAction!.Title.Should().Be("Updated Title");
    }

    [Fact]
    public async Task UpdateAsync_ThrowsWhenActionNotFound()
    {
        // Arrange
        var updateDto = new ActionItemDto { Id = 999, Title = "Test" };

        // Act
        var act = async () => await _service.UpdateAsync(999, updateDto);

        // Assert
        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task CompleteAsync_MarksActionAsCompleted()
    {
        // Arrange
        var action = TestDataBuilder.CreateActionItem(1, "Test Action");
        _context.ActionItems.Add(action);
        await _context.SaveChangesAsync();

        var beforeComplete = DateTime.UtcNow;

        // Act
        await _service.CompleteAsync(1);

        // Assert
        var afterComplete = DateTime.UtcNow;
        // Use a fresh context to verify database state (matches production behavior)
        using var assertContext = _contextFactory.CreateDbContext();
        var completedAction = await assertContext.ActionItems.FindAsync(1);
        completedAction!.Status.Should().Be(ActionItemStatus.Completed);
        completedAction.CompletedAt.Should().NotBeNull();
        completedAction.CompletedAt.Should().BeOnOrAfter(beforeComplete);
        completedAction.CompletedAt.Should().BeOnOrBefore(afterComplete);
    }

    [Fact]
    public async Task CompleteAsync_ThrowsWhenActionNotFound()
    {
        // Act
        var act = async () => await _service.CompleteAsync(999);

        // Assert
        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task CompleteAsync_LogsWarningWhenActionNotFound()
    {
        // Act
        var act = async () => await _service.CompleteAsync(999);

        // Assert
        await act.Should().ThrowAsync<EntityNotFoundException>();

        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("non-existent")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
