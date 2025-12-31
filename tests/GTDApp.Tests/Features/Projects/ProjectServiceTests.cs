using GTDApp.Features.Actions;
using GTDApp.Features.Projects;
using GTDApp.Shared;
using GTDApp.Shared.Exceptions;
using GTDApp.Shared.Persistence;
using GTDApp.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace GTDApp.Tests.Features.Projects;

/// <summary>
/// Unit tests for ProjectService.
/// </summary>
public class ProjectServiceTests : IDisposable
{
    private readonly string _databaseName;
    private readonly GTDDbContext _context;
    private readonly IDbContextFactory<GTDDbContext> _contextFactory;
    private readonly Mock<ILogger<ProjectService>> _loggerMock;
    private readonly ProjectService _service;

    public ProjectServiceTests()
    {
        _databaseName = Guid.NewGuid().ToString();
        _context = TestDbContextFactory.CreateInMemoryContext(_databaseName);
        _contextFactory = TestDbContextFactory.CreateFactory(_context, _databaseName);
        _loggerMock = new Mock<ILogger<ProjectService>>();
        _service = new ProjectService(_contextFactory, _loggerMock.Object);
    }

    [Test]
    public async Task GetActiveProjectsAsync_ReturnsOnlyActiveProjects()
    {
        // Arrange
        var activeProject = TestDataBuilder.CreateProject("Active Project", ProjectStatus.Active);
        var completedProject = TestDataBuilder.CreateProject("Completed Project", ProjectStatus.Completed);
        var onHoldProject = TestDataBuilder.CreateProject("On Hold Project", ProjectStatus.OnHold);

        _context.Projects.AddRange(activeProject, completedProject, onHoldProject);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetActiveProjectsAsync();

        // Assert
        result.Should().HaveCount(1);
        result.Should().OnlyContain(p => p.Status == ProjectStatus.Active);
        result[0].Title.Should().Be("Active Project");
    }

    [Test]
    public async Task GetAllProjectsAsync_ReturnsAllProjectsWhenNoFilter()
    {
        // Arrange
        var project1 = TestDataBuilder.CreateProject("Project 1", ProjectStatus.Active);
        var project2 = TestDataBuilder.CreateProject("Project 2", ProjectStatus.Completed);
        var project3 = TestDataBuilder.CreateProject("Project 3", ProjectStatus.OnHold);

        _context.Projects.AddRange(project1, project2, project3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllProjectsAsync();

        // Assert
        result.Should().HaveCount(3);
    }

    [Test]
    public async Task GetAllProjectsAsync_FiltersByStatus()
    {
        // Arrange
        var activeProject1 = TestDataBuilder.CreateProject("Active 1", ProjectStatus.Active);
        var activeProject2 = TestDataBuilder.CreateProject("Active 2", ProjectStatus.Active);
        var completedProject = TestDataBuilder.CreateProject("Completed", ProjectStatus.Completed);

        _context.Projects.AddRange(activeProject1, activeProject2, completedProject);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllProjectsAsync(ProjectStatus.Active);

        // Assert
        result.Should().HaveCount(2);
        result.Should().OnlyContain(p => p.Status == ProjectStatus.Active);
    }

    [Test]
    public async Task GetByIdAsync_ReturnsProjectWhenExists()
    {
        // Arrange
        var project = TestDataBuilder.CreateProject("Test Project");
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByIdAsync(project.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(project.Id);
        result.Title.Should().Be("Test Project");
    }

    [Test]
    public async Task GetByIdAsync_ReturnsNullWhenNotExists()
    {
        // Act
        var result = await _service.GetByIdAsync(999);

        // Assert
        result.Should().BeNull();
    }

    [Test]
    public async Task GetByIdAsync_IncludesActionItemCounts()
    {
        // Arrange
        var project = TestDataBuilder.CreateProject("Test Project");
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        var action1 = TestDataBuilder.CreateActionItem("Action 1", ActionItemStatus.Active, projectId: project.Id, isNextAction: true);
        var action2 = TestDataBuilder.CreateActionItem("Action 2", ActionItemStatus.Completed, projectId: project.Id);
        var action3 = TestDataBuilder.CreateActionItem("Action 3", ActionItemStatus.Active, projectId: project.Id, isNextAction: true);

        _context.ActionItems.AddRange(action1, action2, action3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetByIdAsync(project.Id);

        // Assert
        result.Should().NotBeNull();
        result!.ActionItemCount.Should().Be(3);
        result.CompletedActionItemCount.Should().Be(1);
        result.NextActionCount.Should().Be(2);
    }

    [Test]
    public async Task GetDetailByIdAsync_IncludesActionItems()
    {
        // Arrange
        var project = TestDataBuilder.CreateProject("Test Project");
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        var action1 = TestDataBuilder.CreateActionItem("Action 1", projectId: project.Id);
        var action2 = TestDataBuilder.CreateActionItem("Action 2", projectId: project.Id);

        _context.ActionItems.AddRange(action1, action2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetDetailByIdAsync(project.Id);

        // Assert
        result.Should().NotBeNull();
        result!.ActionItems.Should().HaveCount(2);
    }

    [Test]
    public async Task GetDetailByIdAsync_IncludesOnlyActiveNextActions()
    {
        // Arrange
        var project = TestDataBuilder.CreateProject("Test Project");
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        var nextAction1 = TestDataBuilder.CreateActionItem("Next 1", ActionItemStatus.Active, projectId: project.Id, isNextAction: true);
        var nextAction2 = TestDataBuilder.CreateActionItem("Next 2", ActionItemStatus.Active, projectId: project.Id, isNextAction: true);
        var completedNextAction = TestDataBuilder.CreateActionItem("Completed Next", ActionItemStatus.Completed, projectId: project.Id, isNextAction: true);
        var regularAction = TestDataBuilder.CreateActionItem("Regular", ActionItemStatus.Active, projectId: project.Id, isNextAction: false);

        _context.ActionItems.AddRange(nextAction1, nextAction2, completedNextAction, regularAction);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetDetailByIdAsync(project.Id);

        // Assert
        result.Should().NotBeNull();
        result!.NextActions.Should().HaveCount(2);
        result.NextActions.Should().OnlyContain(a => a.IsNextAction && a.Status == ActionItemStatus.Active);
    }

    [Test]
    public async Task CreateAsync_CreatesNewProject()
    {
        // Arrange
        var dto = TestDataBuilder.CreateCreateProjectDto("New Project");

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();
        result.Title.Should().Be("New Project");
        result.Status.Should().Be(ProjectStatus.Active);

        var savedProject = await _context.Projects.FindAsync(result.Id);
        savedProject.Should().NotBeNull();
        savedProject!.Title.Should().Be("New Project");
    }

    [Test]
    public async Task CreateAsync_CreatesInitialActionWhenProvided()
    {
        // Arrange
        var dto = TestDataBuilder.CreateCreateProjectDto("New Project", "First Action");

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();

        var initialAction = await _context.ActionItems
            .FirstOrDefaultAsync(a => a.ProjectId == result.Id);

        initialAction.Should().NotBeNull();
        initialAction!.Title.Should().Be("First Action");
        initialAction.IsNextAction.Should().BeTrue();
        initialAction.Status.Should().Be(ActionItemStatus.Active);
    }

    [Test]
    public async Task CreateAsync_DoesNotCreateActionWhenNotProvided()
    {
        // Arrange
        var dto = TestDataBuilder.CreateCreateProjectDto("New Project");

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.ActionItemCount.Should().Be(0);

        var actions = await _context.ActionItems
            .Where(a => a.ProjectId == result.Id)
            .ToListAsync();

        actions.Should().BeEmpty();
    }

    [Test]
    public async Task UpdateAsync_UpdatesProjectSuccessfully()
    {
        // Arrange
        var project = TestDataBuilder.CreateProject("Original Title");
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        var updateDto = new UpdateProjectDto
        {
            Title = "Updated Title",
            Description = "Updated Description",
            Status = ProjectStatus.OnHold,
            Priority = Priority.High
        };

        // Act
        var result = await _service.UpdateAsync(project.Id, updateDto);

        // Assert
        result.Should().NotBeNull();
        result.Title.Should().Be("Updated Title");
        result.Description.Should().Be("Updated Description");
        result.Status.Should().Be(ProjectStatus.OnHold);
        result.Priority.Should().Be(Priority.High);

        // Use a fresh context to verify database state (matches production behavior)
        using var assertContext = _contextFactory.CreateDbContext();
        var savedProject = await assertContext.Projects.FindAsync(project.Id);
        savedProject!.Title.Should().Be("Updated Title");
    }

    [Test]
    public async Task UpdateAsync_ThrowsWhenProjectNotFound()
    {
        // Arrange
        var updateDto = new UpdateProjectDto { Title = "Test" };

        // Act
        var act = async () => await _service.UpdateAsync(999, updateDto);

        // Assert
        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Test]
    public async Task CompleteAsync_MarksProjectAsCompleted()
    {
        // Arrange
        var project = TestDataBuilder.CreateProject("Test Project");
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        var beforeComplete = DateTime.UtcNow;

        // Act
        await _service.CompleteAsync(project.Id);

        // Assert
        var afterComplete = DateTime.UtcNow;
        // Use a fresh context to verify database state (matches production behavior)
        using var assertContext = _contextFactory.CreateDbContext();
        var completedProject = await assertContext.Projects.FindAsync(project.Id);
        completedProject!.Status.Should().Be(ProjectStatus.Completed);
        completedProject.CompletedAt.Should().NotBeNull();
        completedProject.CompletedAt.Should().BeOnOrAfter(beforeComplete);
        completedProject.CompletedAt.Should().BeOnOrBefore(afterComplete);
    }

    [Test]
    public async Task CompleteAsync_ThrowsWhenProjectNotFound()
    {
        // Act
        var act = async () => await _service.CompleteAsync(999);

        // Assert
        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Test]
    public async Task DeleteAsync_DeletesExistingProject()
    {
        // Arrange
        var project = TestDataBuilder.CreateProject("To Delete");
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        // Act
        await _service.DeleteAsync(project.Id);

        // Assert
        // Use a fresh context to verify database state (matches production behavior)
        using var assertContext = _contextFactory.CreateDbContext();
        var deletedProject = await assertContext.Projects.FindAsync(project.Id);
        deletedProject.Should().BeNull();
    }

    [Test]
    public async Task DeleteAsync_ThrowsWhenProjectNotFound()
    {
        // Act
        var act = async () => await _service.DeleteAsync(999);

        // Assert
        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Test]
    public async Task GetAllProjectsAsync_OrdersByStatusThenPriority()
    {
        // Arrange
        var project1 = TestDataBuilder.CreateProject("Active High", ProjectStatus.Active, Priority.High);
        var project2 = TestDataBuilder.CreateProject("Active Low", ProjectStatus.Active, Priority.Low);
        var project3 = TestDataBuilder.CreateProject("Completed High", ProjectStatus.Completed, Priority.High);
        var project4 = TestDataBuilder.CreateProject("On Hold", ProjectStatus.OnHold, Priority.Normal);

        _context.Projects.AddRange(project4, project2, project3, project1);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAllProjectsAsync();

        // Assert
        result.Should().HaveCount(4);
        // Ordering by Status (enum value): Active=0, OnHold=1, Completed=2
        result[0].Status.Should().Be(ProjectStatus.Active);
        result[1].Status.Should().Be(ProjectStatus.Active);
        result[2].Status.Should().Be(ProjectStatus.OnHold);
        result[3].Status.Should().Be(ProjectStatus.Completed);
        // Within Active status, should be ordered by priority descending
        result[0].Priority.Should().Be(Priority.High);
        result[1].Priority.Should().Be(Priority.Low);
    }

    [Test]
    public async Task GetDetailByIdAsync_ReturnsNullWhenProjectNotFound()
    {
        // Act
        var result = await _service.GetDetailByIdAsync(999);

        // Assert
        result.Should().BeNull();
    }

    [Test]
    public async Task GetDetailByIdAsync_OrdersActionItemsCorrectly()
    {
        // Arrange
        var project = TestDataBuilder.CreateProject("Test Project");
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        var nextAction1 = TestDataBuilder.CreateActionItem("Next 1", ActionItemStatus.Active, projectId: project.Id, isNextAction: true);
        nextAction1.CreatedAt = DateTime.UtcNow.AddHours(-2);

        var regularAction = TestDataBuilder.CreateActionItem("Regular", ActionItemStatus.Active, projectId: project.Id, isNextAction: false);
        regularAction.CreatedAt = DateTime.UtcNow.AddHours(-1);

        var nextAction2 = TestDataBuilder.CreateActionItem("Next 2", ActionItemStatus.Active, projectId: project.Id, isNextAction: true);
        nextAction2.CreatedAt = DateTime.UtcNow;

        var completedAction = TestDataBuilder.CreateActionItem("Completed", ActionItemStatus.Completed, projectId: project.Id);

        _context.ActionItems.AddRange(nextAction1, regularAction, nextAction2, completedAction);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetDetailByIdAsync(project.Id);

        // Assert
        result.Should().NotBeNull();
        result!.ActionItems.Should().HaveCount(4);
        // Should be ordered by status, then IsNextAction descending, then CreatedAt
        result.ActionItems[0].Status.Should().Be(ActionItemStatus.Active);
        result.ActionItems[0].IsNextAction.Should().BeTrue();
        result.ActionItems[1].IsNextAction.Should().BeTrue();
        result.ActionItems[2].IsNextAction.Should().BeFalse();
        result.ActionItems[3].Status.Should().Be(ActionItemStatus.Completed);
    }

    [Test]
    public async Task CreateAsync_SetsCreatedAtTimestamp()
    {
        // Arrange
        var beforeCreate = DateTime.UtcNow;
        var dto = TestDataBuilder.CreateCreateProjectDto("New Project");

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        var afterCreate = DateTime.UtcNow;
        result.CreatedAt.Should().BeOnOrAfter(beforeCreate);
        result.CreatedAt.Should().BeOnOrBefore(afterCreate);
    }

    [Test]
    public async Task UpdateAsync_UpdatesAllProperties()
    {
        // Arrange
        var project = TestDataBuilder.CreateProject("Original");
        project.Description = "Original Description";
        project.DesiredOutcome = "Original Outcome";
        project.Priority = Priority.Low;
        project.Status = ProjectStatus.Active;
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        var updateDto = new UpdateProjectDto
        {
            Title = "Updated",
            Description = "Updated Description",
            DesiredOutcome = "Updated Outcome",
            Status = ProjectStatus.OnHold,
            Priority = Priority.High,
            StartDate = DateTime.UtcNow.AddDays(1),
            DueDate = DateTime.UtcNow.AddDays(30),
            Deadline = DateTime.UtcNow.AddDays(35)
        };

        // Act
        var result = await _service.UpdateAsync(project.Id, updateDto);

        // Assert
        result.Title.Should().Be("Updated");
        result.Description.Should().Be("Updated Description");
        result.DesiredOutcome.Should().Be("Updated Outcome");
        result.Status.Should().Be(ProjectStatus.OnHold);
        result.Priority.Should().Be(Priority.High);
        result.StartDate.Should().Be(updateDto.StartDate);
        result.DueDate.Should().Be(updateDto.DueDate);
        result.Deadline.Should().Be(updateDto.Deadline);
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
