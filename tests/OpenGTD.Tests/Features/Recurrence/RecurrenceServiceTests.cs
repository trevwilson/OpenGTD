using OpenGTD.Features.Recurrence;
using OpenGTD.Shared;
using OpenGTD.Shared.Exceptions;
using OpenGTD.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace OpenGTD.Tests.Features.Recurrence;

/// <summary>
/// Unit tests for RecurrenceService.
/// </summary>
public class RecurrenceServiceTests : ServiceTestBase
{
    private Mock<ILogger<RecurrenceService>> _loggerMock = null!;
    private RecurrenceService _service = null!;

    [Before(Test)]
    public void SetUpMocks()
    {
        _loggerMock = new Mock<ILogger<RecurrenceService>>();
        _service = new RecurrenceService(Context, _loggerMock.Object);
    }

    [Test]
    public async Task CreateAsync_CreatesPatternWithoutInstance()
    {
        // Arrange
        var dto = new CreateRecurrencePatternDto
        {
            Type = RecurrenceType.Fixed,
            Frequency = RecurrenceFrequency.Weekly,
            DaysOfWeek = DaysOfWeek.Monday,
            TemplateTitle = "Weekly Review",
            TemplatePriority = Priority.High,
            TemplateIsNextAction = true
        };

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().NotBe(Guid.Empty);
        result.TemplateTitle.Should().Be("Weekly Review");
        result.OccurrenceCount.Should().Be(0);
        result.CurrentActionItemId.Should().BeNull();

        // Verify no action instances were created
        var actions = await Context.ActionItems.ToListAsync();
        actions.Should().BeEmpty();
    }

    [Test]
    public async Task CreateFromSyncAsync_CreatesPatternWithState()
    {
        // Arrange
        var patternId = Guid.NewGuid();
        var actionId = Guid.NewGuid();
        var createdAt = DateTime.UtcNow.AddDays(-1);

        var dto = new CreateRecurrencePatternFromSyncDto
        {
            Id = patternId,
            Type = RecurrenceType.Fixed,
            Frequency = RecurrenceFrequency.Daily,
            FixedInterval = 2,
            TemplateTitle = "Daily Task",
            TemplatePriority = Priority.Normal,
            TemplateIsNextAction = false,
            OccurrenceCount = 3,
            IsActive = true,
            CurrentActionItemId = null, // FK would fail if we set an ID that doesn't exist
            CreatedAt = createdAt
        };

        // Act
        var result = await _service.CreateFromSyncAsync(dto);

        // Assert
        result.Id.Should().Be(patternId);
        result.OccurrenceCount.Should().Be(3);
        result.CurrentActionItemId.Should().BeNull();
        result.CreatedAt.Should().Be(createdAt);
    }

    [Test]
    public async Task CreateFromSyncAsync_UpdatesExistingPattern()
    {
        // Arrange
        var existing = TestDataBuilder.CreateRecurrencePattern("Original");
        Context.RecurrencePatterns.Add(existing);
        await Context.SaveChangesAsync();

        var dto = new CreateRecurrencePatternFromSyncDto
        {
            Id = existing.Id,
            Type = RecurrenceType.Relative,
            IntervalValue = 5,
            IntervalUnit = IntervalUnit.Days,
            TemplateTitle = "Updated",
            TemplatePriority = Priority.Urgent,
            TemplateIsNextAction = true,
            OccurrenceCount = 2,
            IsActive = false,
            CurrentActionItemId = null // FK would fail if we set an ID that doesn't exist
        };

        // Act
        var result = await _service.CreateFromSyncAsync(dto);

        // Assert
        result.TemplateTitle.Should().Be("Updated");
        result.Type.Should().Be(RecurrenceType.Relative);
        result.IntervalValue.Should().Be(5);
        result.OccurrenceCount.Should().Be(2);
        result.IsActive.Should().BeFalse();
    }

    [Test]
    public async Task UpdateAsync_UpdatesPatternSuccessfully()
    {
        // Arrange
        var createDto = new CreateRecurrencePatternDto
        {
            Type = RecurrenceType.Fixed,
            Frequency = RecurrenceFrequency.Daily,
            TemplateTitle = "Original Title"
        };
        var pattern = await _service.CreateAsync(createDto);

        var updateDto = new UpdateRecurrencePatternDto
        {
            Type = RecurrenceType.Fixed,
            Frequency = RecurrenceFrequency.Weekly,
            TemplateTitle = "Updated Title",
            TemplatePriority = Priority.Urgent
        };

        // Act
        var result = await _service.UpdateAsync(pattern.Id, updateDto);

        // Assert
        result.TemplateTitle.Should().Be("Updated Title");
        result.Frequency.Should().Be(RecurrenceFrequency.Weekly);
        result.TemplatePriority.Should().Be(Priority.Urgent);
    }

    [Test]
    public async Task UpdateAsync_ThrowsWhenPatternNotFound()
    {
        // Arrange
        var updateDto = new UpdateRecurrencePatternDto
        {
            Type = RecurrenceType.Fixed,
            Frequency = RecurrenceFrequency.Daily,
            TemplateTitle = "Test"
        };

        // Act & Assert
        var act = async () => await _service.UpdateAsync(Guid.NewGuid(), updateDto);
        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Test]
    public async Task UpdateFromSyncAsync_UpdatesExistingPattern()
    {
        // Arrange
        var existing = TestDataBuilder.CreateRecurrencePattern("Original");
        Context.RecurrencePatterns.Add(existing);
        await Context.SaveChangesAsync();

        var dto = new UpdateRecurrencePatternFromSyncDto
        {
            Id = existing.Id,
            Type = RecurrenceType.Fixed,
            Frequency = RecurrenceFrequency.Monthly,
            TemplateTitle = "Updated",
            TemplatePriority = Priority.High,
            TemplateIsNextAction = true,
            OccurrenceCount = 4,
            IsActive = true
        };

        // Act
        await _service.UpdateFromSyncAsync(existing.Id, dto);

        // Assert
        var updated = await _service.GetByIdAsync(existing.Id);
        updated!.TemplateTitle.Should().Be("Updated");
        updated.Frequency.Should().Be(RecurrenceFrequency.Monthly);
        updated.OccurrenceCount.Should().Be(4);
    }

    [Test]
    public async Task UpdateFromSyncAsync_CreatesWhenMissing()
    {
        // Arrange
        var id = Guid.NewGuid();
        var dto = new UpdateRecurrencePatternFromSyncDto
        {
            Id = id,
            Type = RecurrenceType.Fixed,
            Frequency = RecurrenceFrequency.Yearly,
            TemplateTitle = "Created from sync",
            TemplatePriority = Priority.Normal,
            TemplateIsNextAction = false,
            OccurrenceCount = 1,
            IsActive = true
        };

        // Act
        await _service.UpdateFromSyncAsync(id, dto);

        // Assert
        var created = await _service.GetByIdAsync(id);
        created.Should().NotBeNull();
        created!.TemplateTitle.Should().Be("Created from sync");
    }

    [Test]
    public async Task DeactivateAsync_SetsIsActiveFalse()
    {
        // Arrange
        var dto = new CreateRecurrencePatternDto
        {
            Type = RecurrenceType.Fixed,
            Frequency = RecurrenceFrequency.Daily,
            TemplateTitle = "Test task"
        };
        var pattern = await _service.CreateAsync(dto);

        // Act
        await _service.DeactivateAsync(pattern.Id);

        // Assert
        var updated = await _service.GetByIdAsync(pattern.Id);
        updated!.IsActive.Should().BeFalse();
    }

    [Test]
    public async Task ReactivateAsync_SetsIsActiveTrue()
    {
        // Arrange
        var dto = new CreateRecurrencePatternDto
        {
            Type = RecurrenceType.Fixed,
            Frequency = RecurrenceFrequency.Daily,
            TemplateTitle = "Test task"
        };
        var pattern = await _service.CreateAsync(dto);
        await _service.DeactivateAsync(pattern.Id);

        // Act
        await _service.ReactivateAsync(pattern.Id);

        // Assert
        var updated = await _service.GetByIdAsync(pattern.Id);
        updated!.IsActive.Should().BeTrue();
    }

    [Test]
    public async Task DeleteAsync_RemovesPattern()
    {
        // Arrange
        var dto = new CreateRecurrencePatternDto
        {
            Type = RecurrenceType.Fixed,
            Frequency = RecurrenceFrequency.Daily,
            TemplateTitle = "Test task"
        };
        var pattern = await _service.CreateAsync(dto);

        // Act
        await _service.DeleteAsync(pattern.Id);

        // Assert
        var deleted = await _service.GetByIdAsync(pattern.Id);
        deleted.Should().BeNull();
    }

    [Test]
    public async Task DeleteAsync_ThrowsWhenPatternNotFound()
    {
        // Act & Assert
        var act = async () => await _service.DeleteAsync(Guid.NewGuid());
        await act.Should().ThrowAsync<EntityNotFoundException>();
    }
}
