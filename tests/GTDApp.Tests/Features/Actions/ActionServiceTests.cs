using FluentValidation;
using GTDApp.Features.Actions;
using GTDApp.Features.Actions.Dependencies;
using GTDApp.Features.Contexts;
using GTDApp.Features.Projects;
using GTDApp.Shared;
using GTDApp.Shared.Exceptions;
using GTDApp.Shared.Persistence;
using GTDApp.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace GTDApp.Tests.Features.Actions;

/// <summary>
/// Unit tests for ActionService.
/// </summary>
public class ActionServiceTests : IDisposable
{
    private readonly string _databaseName;
    private readonly GTDDbContext _context;
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly IValidator<ActionItemDto> _validator;
    private readonly Mock<ILogger<ActionService>> _loggerMock;
    private readonly ActionService _service;

    public ActionServiceTests()
    {
        _databaseName = Guid.NewGuid().ToString();
        _context = TestDbContextFactory.CreateInMemoryContext(_databaseName);
        _contextFactory = TestDbContextFactory.CreateFactory(_context, _databaseName);
        _validator = new ActionItemDtoValidator();
        _loggerMock = new Mock<ILogger<ActionService>>();
        _service = new ActionService(_contextFactory, _validator, _loggerMock.Object);
    }

    [Fact]
    public async Task GetNextActionsAsync_ReturnsOnlyActiveItems()
    {
        // Arrange
        var activeAction = TestDataBuilder.CreateActionItem("Active Action", ActionItemStatus.Active, isNextAction: true);
        var completedAction = TestDataBuilder.CreateActionItem("Completed Action", ActionItemStatus.Completed, isNextAction: true);
        var waitingAction = TestDataBuilder.CreateActionItem("Waiting Action", ActionItemStatus.Waiting, isNextAction: true);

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
        var availableAction = TestDataBuilder.CreateActionItem("Available Now", isNextAction: true);
        availableAction.StartDate = DateTime.UtcNow.AddDays(-1);

        var futureAction = TestDataBuilder.CreateActionItem("Future Action", isNextAction: true);
        futureAction.StartDate = DateTime.UtcNow.AddDays(1);

        var noStartDateAction = TestDataBuilder.CreateActionItem("No Start Date", isNextAction: true);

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
        var context1 = TestDataBuilder.CreateContext("@computer");
        var context2 = TestDataBuilder.CreateContext("@phone");
        _context.Contexts.AddRange(context1, context2);
        await _context.SaveChangesAsync();

        var action1 = TestDataBuilder.CreateActionItem("Computer Action", contextId: context1.Id, isNextAction: true);
        var action2 = TestDataBuilder.CreateActionItem("Phone Action", contextId: context2.Id, isNextAction: true);
        var action3 = TestDataBuilder.CreateActionItem("No Context Action", isNextAction: true);

        _context.ActionItems.AddRange(action1, action2, action3);
        await _context.SaveChangesAsync();

        var filter = new ActionFilterDto { ContextId = context1.Id };

        // Act
        var result = await _service.GetNextActionsAsync(filter);

        // Assert
        result.Should().HaveCount(1);
        result[0].Title.Should().Be("Computer Action");
        result[0].ContextId.Should().Be(context1.Id);
    }

    [Fact]
    public async Task GetNextActionsAsync_FiltersByEnergyLevel()
    {
        // Arrange
        var action1 = TestDataBuilder.CreateActionItem("High Energy", isNextAction: true);
        action1.EnergyLevel = EnergyLevel.High;

        var action2 = TestDataBuilder.CreateActionItem("Low Energy", isNextAction: true);
        action2.EnergyLevel = EnergyLevel.Low;

        var action3 = TestDataBuilder.CreateActionItem("No Energy", isNextAction: true);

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
        var action1 = TestDataBuilder.CreateActionItem("Quick 15 min", isNextAction: true);
        action1.EstimatedMinutes = 15;

        var action2 = TestDataBuilder.CreateActionItem("Long 60 min", isNextAction: true);
        action2.EstimatedMinutes = 60;

        var action3 = TestDataBuilder.CreateActionItem("No estimate", isNextAction: true);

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
        var nextAction = TestDataBuilder.CreateActionItem("Next Action", isNextAction: true);
        var regularAction = TestDataBuilder.CreateActionItem("Regular Action", isNextAction: false);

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
        var actionWithDeadline = TestDataBuilder.CreateActionItem("Has Deadline", isNextAction: true);
        actionWithDeadline.Deadline = DateTime.UtcNow.AddDays(3);

        var actionWithoutDeadline = TestDataBuilder.CreateActionItem("No Deadline", isNextAction: true);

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
        var urgentAction = TestDataBuilder.CreateActionItem("Urgent - Due Today", isNextAction: true);
        urgentAction.Deadline = DateTime.UtcNow.AddHours(6);
        urgentAction.Priority = Priority.Low;

        var importantAction = TestDataBuilder.CreateActionItem("Important - High Priority", isNextAction: true);
        importantAction.Priority = Priority.High;

        var laterAction = TestDataBuilder.CreateActionItem("Later - Due Next Week", isNextAction: true);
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
        var context = TestDataBuilder.CreateContext("@computer");
        _context.Contexts.Add(context);
        await _context.SaveChangesAsync();

        var project = TestDataBuilder.CreateProject("Test Project");
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        var action = TestDataBuilder.CreateActionItem("Test Action", contextId: context.Id, projectId: project.Id, isNextAction: true);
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
        var highPriorityAction = TestDataBuilder.CreateActionItem("High Priority", isNextAction: true);
        highPriorityAction.Priority = Priority.High;

        var lowPriorityAction = TestDataBuilder.CreateActionItem("Low Priority", isNextAction: true);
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
        var project1 = TestDataBuilder.CreateProject("Project 1");
        var project2 = TestDataBuilder.CreateProject("Project 2");
        _context.Projects.AddRange(project1, project2);
        await _context.SaveChangesAsync();

        var action1 = TestDataBuilder.CreateActionItem("Action 1", projectId: project1.Id, isNextAction: true);
        var action2 = TestDataBuilder.CreateActionItem("Action 2", projectId: project2.Id, isNextAction: true);
        var action3 = TestDataBuilder.CreateActionItem("Action 3", isNextAction: true);

        _context.ActionItems.AddRange(action1, action2, action3);
        await _context.SaveChangesAsync();

        var filter = new ActionFilterDto { ProjectId = project1.Id };

        // Act
        var result = await _service.GetNextActionsAsync(filter);

        // Assert
        result.Should().HaveCount(1);
        result[0].ProjectId.Should().Be(project1.Id);
        result[0].Title.Should().Be("Action 1");
    }

    [Fact]
    public async Task GetAllActionsAsync_RespectsStatusFilter()
    {
        // Arrange
        var activeAction = TestDataBuilder.CreateActionItem("Active", ActionItemStatus.Active);
        var completedAction = TestDataBuilder.CreateActionItem("Completed", ActionItemStatus.Completed);
        var waitingAction = TestDataBuilder.CreateActionItem("Waiting", ActionItemStatus.Waiting);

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
        var activeAction = TestDataBuilder.CreateActionItem("Active", ActionItemStatus.Active);
        var completedAction = TestDataBuilder.CreateActionItem("Completed", ActionItemStatus.Completed);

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
        var futureAction = TestDataBuilder.CreateActionItem("Future", ActionItemStatus.Completed);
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
        var action = TestDataBuilder.CreateActionItem("Test Action");
        _context.ActionItems.Add(action);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByIdAsync(action.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(action.Id);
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
        var action = TestDataBuilder.CreateActionItem("Original Title");
        _context.ActionItems.Add(action);
        await _context.SaveChangesAsync();

        var updateDto = new ActionItemDto
        {
            Id = action.Id,
            Title = "Updated Title",
            Description = "Updated Description",
            Priority = Priority.High,
            Status = ActionItemStatus.Active,
            IsNextAction = true
        };

        // Act
        var result = await _service.UpdateAsync(action.Id, updateDto);

        // Assert
        result.Should().NotBeNull();
        result.Title.Should().Be("Updated Title");
        result.Description.Should().Be("Updated Description");
        result.Priority.Should().Be(Priority.High);
        result.IsNextAction.Should().BeTrue();

        // Use a fresh context to verify database state (matches production behavior)
        using var assertContext = _contextFactory.CreateDbContext();
        var savedAction = await assertContext.ActionItems.FindAsync(action.Id);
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
        var action = TestDataBuilder.CreateActionItem("Test Action");
        _context.ActionItems.Add(action);
        await _context.SaveChangesAsync();

        var beforeComplete = DateTime.UtcNow;

        // Act
        await _service.CompleteAsync(action.Id);

        // Assert
        var afterComplete = DateTime.UtcNow;
        // Use a fresh context to verify database state (matches production behavior)
        using var assertContext = _contextFactory.CreateDbContext();
        var completedAction = await assertContext.ActionItems.FindAsync(action.Id);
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

    [Fact]
    public async Task CompleteAsync_ClearsIsNextAction()
    {
        // Arrange
        var action = TestDataBuilder.CreateActionItem("Test Action");
        action.IsNextAction = true;
        _context.ActionItems.Add(action);
        await _context.SaveChangesAsync();

        // Act
        await _service.CompleteAsync(action.Id);

        // Assert - Use fresh context to verify database state
        using var assertContext = _contextFactory.CreateDbContext();
        var completedAction = await assertContext.ActionItems.FindAsync(action.Id);
        completedAction!.IsNextAction.Should().BeFalse();
    }

    [Fact]
    public async Task CreateAsync_CreatesActionSuccessfully()
    {
        // Arrange
        var context = TestDataBuilder.CreateContext("@computer");
        _context.Contexts.Add(context);
        await _context.SaveChangesAsync();

        var createDto = new ActionItemDto
        {
            Title = "New Action",
            Description = "Action Description",
            ContextId = context.Id,
            Priority = Priority.High,
            EnergyLevel = EnergyLevel.Medium,
            EstimatedMinutes = 30,
            Status = ActionItemStatus.Active,
            IsNextAction = true
        };

        // Act
        var result = await _service.CreateAsync(createDto);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().BeGreaterThan(0);
        result.Title.Should().Be("New Action");
        result.Description.Should().Be("Action Description");
        result.ContextId.Should().Be(context.Id);
        result.Priority.Should().Be(Priority.High);
        result.EnergyLevel.Should().Be(EnergyLevel.Medium);
        result.EstimatedMinutes.Should().Be(30);
        result.IsNextAction.Should().BeTrue();

        // Use a fresh context to verify database state
        using var assertContext = _contextFactory.CreateDbContext();
        var savedAction = await assertContext.ActionItems.FindAsync(result.Id);
        savedAction.Should().NotBeNull();
        savedAction!.Title.Should().Be("New Action");
    }

    [Fact]
    public async Task GetByIdAsync_IncludesDependencies()
    {
        // Arrange
        var prerequisite = TestDataBuilder.CreateActionItem("Prerequisite Task");
        var dependent = TestDataBuilder.CreateActionItem("Dependent Task");
        _context.ActionItems.AddRange(prerequisite, dependent);
        await _context.SaveChangesAsync();

        var dependency = new TaskDependency
        {
            DependentTaskId = dependent.Id,
            PrerequisiteTaskId = prerequisite.Id,
            CreatedAt = DateTime.UtcNow
        };
        _context.TaskDependencies.Add(dependency);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByIdAsync(dependent.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Prerequisites.Should().HaveCount(1);
        result.Prerequisites[0].PrerequisiteTaskId.Should().Be(prerequisite.Id);
        result.Prerequisites[0].PrerequisiteTaskTitle.Should().Be("Prerequisite Task");
    }

    [Fact]
    public async Task GetByIdAsync_SetsIsBlockedWhenPrerequisitesIncomplete()
    {
        // Arrange
        var prerequisite = TestDataBuilder.CreateActionItem("Incomplete Prerequisite");
        prerequisite.Status = ActionItemStatus.Active; // Not completed
        var dependent = TestDataBuilder.CreateActionItem("Dependent Task");
        _context.ActionItems.AddRange(prerequisite, dependent);
        await _context.SaveChangesAsync();

        var dependency = new TaskDependency
        {
            DependentTaskId = dependent.Id,
            PrerequisiteTaskId = prerequisite.Id,
            CreatedAt = DateTime.UtcNow
        };
        _context.TaskDependencies.Add(dependency);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByIdAsync(dependent.Id);

        // Assert
        result.Should().NotBeNull();
        result!.IsBlocked.Should().BeTrue();
    }

    [Fact]
    public async Task GetByIdAsync_SetsIsBlockedFalseWhenPrerequisitesComplete()
    {
        // Arrange
        var prerequisite = TestDataBuilder.CreateActionItem("Complete Prerequisite");
        prerequisite.Status = ActionItemStatus.Completed;
        var dependent = TestDataBuilder.CreateActionItem("Dependent Task");
        _context.ActionItems.AddRange(prerequisite, dependent);
        await _context.SaveChangesAsync();

        var dependency = new TaskDependency
        {
            DependentTaskId = dependent.Id,
            PrerequisiteTaskId = prerequisite.Id,
            CreatedAt = DateTime.UtcNow
        };
        _context.TaskDependencies.Add(dependency);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByIdAsync(dependent.Id);

        // Assert
        result.Should().NotBeNull();
        result!.IsBlocked.Should().BeFalse();
    }

    [Fact]
    public async Task AddDependencyAsync_CreatesDependencySuccessfully()
    {
        // Arrange
        var prerequisite = TestDataBuilder.CreateActionItem("Prerequisite");
        var dependent = TestDataBuilder.CreateActionItem("Dependent");
        _context.ActionItems.AddRange(prerequisite, dependent);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.AddDependencyAsync(dependent.Id, prerequisite.Id);

        // Assert
        result.Should().NotBeNull();
        result.DependentTaskId.Should().Be(dependent.Id);
        result.PrerequisiteTaskId.Should().Be(prerequisite.Id);
        result.DependentTaskTitle.Should().Be("Dependent");
        result.PrerequisiteTaskTitle.Should().Be("Prerequisite");

        // Use a fresh context to verify database state
        using var assertContext = _contextFactory.CreateDbContext();
        var dependency = await assertContext.TaskDependencies
            .FirstOrDefaultAsync(td => td.DependentTaskId == dependent.Id && td.PrerequisiteTaskId == prerequisite.Id);
        dependency.Should().NotBeNull();
    }

    [Fact]
    public async Task AddDependencyAsync_ThrowsWhenSelfDependency()
    {
        // Arrange
        var action = TestDataBuilder.CreateActionItem("Test Action");
        _context.ActionItems.Add(action);
        await _context.SaveChangesAsync();

        // Act
        var act = async () => await _service.AddDependencyAsync(action.Id, action.Id);

        // Assert
        await act.Should().ThrowAsync<DependencyValidationException>()
            .WithMessage("A task cannot depend on itself.");
    }

    [Fact]
    public async Task AddDependencyAsync_ThrowsWhenDependencyAlreadyExists()
    {
        // Arrange
        var prerequisite = TestDataBuilder.CreateActionItem("Prerequisite");
        var dependent = TestDataBuilder.CreateActionItem("Dependent");
        _context.ActionItems.AddRange(prerequisite, dependent);
        await _context.SaveChangesAsync();

        var existingDependency = new TaskDependency
        {
            DependentTaskId = dependent.Id,
            PrerequisiteTaskId = prerequisite.Id,
            CreatedAt = DateTime.UtcNow
        };
        _context.TaskDependencies.Add(existingDependency);
        await _context.SaveChangesAsync();

        // Act
        var act = async () => await _service.AddDependencyAsync(dependent.Id, prerequisite.Id);

        // Assert
        await act.Should().ThrowAsync<DependencyValidationException>()
            .WithMessage("This dependency already exists.");
    }

    [Fact]
    public async Task AddDependencyAsync_ThrowsWhenCircularDependency()
    {
        // Arrange
        var task1 = TestDataBuilder.CreateActionItem("Task 1");
        var task2 = TestDataBuilder.CreateActionItem("Task 2");
        var task3 = TestDataBuilder.CreateActionItem("Task 3");
        _context.ActionItems.AddRange(task1, task2, task3);
        await _context.SaveChangesAsync();

        // Create chain: 1 -> 2 -> 3 (task 2 depends on task 1, task 3 depends on task 2)
        var dep1 = new TaskDependency { DependentTaskId = task2.Id, PrerequisiteTaskId = task1.Id, CreatedAt = DateTime.UtcNow };
        var dep2 = new TaskDependency { DependentTaskId = task3.Id, PrerequisiteTaskId = task2.Id, CreatedAt = DateTime.UtcNow };
        _context.TaskDependencies.AddRange(dep1, dep2);
        await _context.SaveChangesAsync();

        // Act - Try to create 1 -> 3 (would create cycle: 1 -> 3 -> 2 -> 1)
        var act = async () => await _service.AddDependencyAsync(task1.Id, task3.Id);

        // Assert
        await act.Should().ThrowAsync<DependencyValidationException>()
            .WithMessage("*circular dependency*");
    }

    [Fact]
    public async Task RemoveDependencyAsync_RemovesDependencySuccessfully()
    {
        // Arrange
        var prerequisite = TestDataBuilder.CreateActionItem("Prerequisite");
        var dependent = TestDataBuilder.CreateActionItem("Dependent");
        _context.ActionItems.AddRange(prerequisite, dependent);
        await _context.SaveChangesAsync();

        var dependency = new TaskDependency
        {
            DependentTaskId = dependent.Id,
            PrerequisiteTaskId = prerequisite.Id,
            CreatedAt = DateTime.UtcNow
        };
        _context.TaskDependencies.Add(dependency);
        await _context.SaveChangesAsync();

        // Act
        await _service.RemoveDependencyAsync(dependent.Id, prerequisite.Id);

        // Assert - Use a fresh context to verify database state
        using var assertContext = _contextFactory.CreateDbContext();
        var removedDependency = await assertContext.TaskDependencies
            .FirstOrDefaultAsync(td => td.DependentTaskId == dependent.Id && td.PrerequisiteTaskId == prerequisite.Id);
        removedDependency.Should().BeNull();
    }

    [Fact]
    public async Task RemoveDependencyAsync_ThrowsWhenDependencyNotFound()
    {
        // Act
        var act = async () => await _service.RemoveDependencyAsync(2, 1);

        // Assert
        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task GetDependenciesAsync_ReturnsAllDependenciesForTask()
    {
        // Arrange
        var task1 = TestDataBuilder.CreateActionItem("Task 1");
        var task2 = TestDataBuilder.CreateActionItem("Task 2");
        var task3 = TestDataBuilder.CreateActionItem("Task 3");
        _context.ActionItems.AddRange(task1, task2, task3);
        await _context.SaveChangesAsync();

        // Task 2 depends on Task 1 (prerequisite)
        var dep1 = new TaskDependency { DependentTaskId = task2.Id, PrerequisiteTaskId = task1.Id, CreatedAt = DateTime.UtcNow };
        // Task 3 depends on Task 2 (dependent)
        var dep2 = new TaskDependency { DependentTaskId = task3.Id, PrerequisiteTaskId = task2.Id, CreatedAt = DateTime.UtcNow };
        _context.TaskDependencies.AddRange(dep1, dep2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetDependenciesAsync(task2.Id);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(d => d.DependentTaskId == task2.Id && d.PrerequisiteTaskId == task1.Id);
        result.Should().Contain(d => d.DependentTaskId == task3.Id && d.PrerequisiteTaskId == task2.Id);
    }

    [Fact]
    public async Task DetectCircularDependencyAsync_ReturnsTrueWhenCycleWouldBeCreated()
    {
        // Arrange
        var task1 = TestDataBuilder.CreateActionItem("Task 1");
        var task2 = TestDataBuilder.CreateActionItem("Task 2");
        _context.ActionItems.AddRange(task1, task2);
        await _context.SaveChangesAsync();

        // Create 2 -> 1 (task 2 depends on task 1)
        var dep = new TaskDependency { DependentTaskId = task2.Id, PrerequisiteTaskId = task1.Id, CreatedAt = DateTime.UtcNow };
        _context.TaskDependencies.Add(dep);
        await _context.SaveChangesAsync();

        // Act - Check if adding 1 -> 2 would create a cycle
        var result = await _service.DetectCircularDependencyAsync(task1.Id, task2.Id);

        // Assert
        result.Should().BeTrue("Task 2 depends on task 1, so adding 1 -> 2 would create a cycle: 1 -> 2 -> 1");
    }

    [Fact]
    public async Task DetectCircularDependencyAsync_ReturnsFalseWhenNoCycle()
    {
        // Arrange
        var task1 = TestDataBuilder.CreateActionItem("Task 1");
        var task2 = TestDataBuilder.CreateActionItem("Task 2");
        var task3 = TestDataBuilder.CreateActionItem("Task 3");
        _context.ActionItems.AddRange(task1, task2, task3);
        await _context.SaveChangesAsync();

        // Create 1 -> 2 (task 2 depends on task 1)
        var dep = new TaskDependency { DependentTaskId = task2.Id, PrerequisiteTaskId = task1.Id, CreatedAt = DateTime.UtcNow };
        _context.TaskDependencies.Add(dep);
        await _context.SaveChangesAsync();

        // Act - Check if 3 -> 1 would create a cycle (it wouldn't)
        var result = await _service.DetectCircularDependencyAsync(task3.Id, task1.Id);

        // Assert
        result.Should().BeFalse();
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
