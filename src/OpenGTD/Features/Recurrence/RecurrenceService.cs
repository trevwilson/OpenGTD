using Microsoft.EntityFrameworkCore;
using OpenGTD.Shared.Exceptions;
using OpenGTD.Shared.Persistence;

namespace OpenGTD.Features.Recurrence;

/// <summary>
/// Service for managing recurrence patterns.
/// Instance generation is handled client-side for offline support.
/// </summary>
public class RecurrenceService : IRecurrenceService
{
    private readonly GTDDbContext _context;
    private readonly ILogger<RecurrenceService> _logger;

    public RecurrenceService(GTDDbContext context, ILogger<RecurrenceService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<RecurrencePattern>> GetAllAsync()
    {
        return await _context.RecurrencePatterns
            .OrderByDescending(r => r.IsActive)
            .ThenByDescending(r => r.CreatedAt)
            .ToListAsync();
    }

    public async Task<RecurrencePattern?> GetByIdAsync(Guid id)
    {
        return await _context.RecurrencePatterns.FindAsync(id);
    }

    public async Task<RecurrencePattern> CreateAsync(CreateRecurrencePatternDto dto)
    {
        _logger.LogInformation("Creating recurrence pattern: {Title}", dto.TemplateTitle);

        var pattern = new RecurrencePattern
        {
            Type = dto.Type,
            Frequency = dto.Frequency,
            FixedInterval = dto.FixedInterval,
            DaysOfWeek = dto.DaysOfWeek,
            DayOfMonth = dto.DayOfMonth,
            WeekOfMonth = dto.WeekOfMonth,
            MonthOfYear = dto.MonthOfYear,
            IntervalValue = dto.IntervalValue,
            IntervalUnit = dto.IntervalUnit,
            StartTime = dto.StartTime,
            EndDate = dto.EndDate,
            MaxOccurrences = dto.MaxOccurrences,
            OccurrenceCount = 0,
            IsActive = true,
            TemplateTitle = dto.TemplateTitle,
            TemplateDescription = dto.TemplateDescription,
            TemplateContextId = dto.TemplateContextId,
            TemplateProjectId = dto.TemplateProjectId,
            TemplatePriority = dto.TemplatePriority,
            TemplateEnergyLevel = dto.TemplateEnergyLevel,
            TemplateEstimatedMinutes = dto.TemplateEstimatedMinutes,
            TemplateIsNextAction = dto.TemplateIsNextAction
        };

        _context.RecurrencePatterns.Add(pattern);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Recurrence pattern {PatternId} created", pattern.Id);

        return pattern;
    }

    public async Task<RecurrencePattern> CreateFromSyncAsync(CreateRecurrencePatternFromSyncDto dto)
    {
        _logger.LogInformation("Creating/updating recurrence pattern from sync: {Id}", dto.Id);

        var existing = await _context.RecurrencePatterns.FindAsync(dto.Id);
        if (existing != null)
        {
            ApplySyncFields(existing, dto);
            if (dto.ModifiedAt.HasValue)
            {
                existing.ModifiedAt = dto.ModifiedAt.Value;
            }
            await _context.SaveChangesAsync();
            return existing;
        }

        var pattern = new RecurrencePattern
        {
            Id = dto.Id,
            Type = dto.Type,
            Frequency = dto.Frequency,
            FixedInterval = dto.FixedInterval,
            DaysOfWeek = dto.DaysOfWeek,
            DayOfMonth = dto.DayOfMonth,
            WeekOfMonth = dto.WeekOfMonth,
            MonthOfYear = dto.MonthOfYear,
            IntervalValue = dto.IntervalValue,
            IntervalUnit = dto.IntervalUnit,
            StartTime = dto.StartTime,
            EndDate = dto.EndDate,
            MaxOccurrences = dto.MaxOccurrences,
            OccurrenceCount = dto.OccurrenceCount,
            IsActive = dto.IsActive,
            CurrentActionItemId = dto.CurrentActionItemId,
            TemplateTitle = dto.TemplateTitle,
            TemplateDescription = dto.TemplateDescription,
            TemplateContextId = dto.TemplateContextId,
            TemplateProjectId = dto.TemplateProjectId,
            TemplatePriority = dto.TemplatePriority,
            TemplateEnergyLevel = dto.TemplateEnergyLevel,
            TemplateEstimatedMinutes = dto.TemplateEstimatedMinutes,
            TemplateIsNextAction = dto.TemplateIsNextAction
        };

        if (dto.CreatedAt.HasValue)
        {
            pattern.CreatedAt = dto.CreatedAt.Value;
        }

        if (dto.ModifiedAt.HasValue)
        {
            pattern.ModifiedAt = dto.ModifiedAt.Value;
        }

        _context.RecurrencePatterns.Add(pattern);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Recurrence pattern {PatternId} created from sync", pattern.Id);
        return pattern;
    }

    public async Task<RecurrencePattern> UpdateAsync(Guid id, UpdateRecurrencePatternDto dto)
    {
        _logger.LogInformation("Updating recurrence pattern {Id}", id);

        var pattern = await _context.RecurrencePatterns.FindAsync(id);
        if (pattern == null)
        {
            throw new EntityNotFoundException("RecurrencePattern", id);
        }

        pattern.Type = dto.Type;
        pattern.Frequency = dto.Frequency;
        pattern.FixedInterval = dto.FixedInterval;
        pattern.DaysOfWeek = dto.DaysOfWeek;
        pattern.DayOfMonth = dto.DayOfMonth;
        pattern.WeekOfMonth = dto.WeekOfMonth;
        pattern.MonthOfYear = dto.MonthOfYear;
        pattern.IntervalValue = dto.IntervalValue;
        pattern.IntervalUnit = dto.IntervalUnit;
        pattern.StartTime = dto.StartTime;
        pattern.EndDate = dto.EndDate;
        pattern.MaxOccurrences = dto.MaxOccurrences;
        pattern.TemplateTitle = dto.TemplateTitle;
        pattern.TemplateDescription = dto.TemplateDescription;
        pattern.TemplateContextId = dto.TemplateContextId;
        pattern.TemplateProjectId = dto.TemplateProjectId;
        pattern.TemplatePriority = dto.TemplatePriority;
        pattern.TemplateEnergyLevel = dto.TemplateEnergyLevel;
        pattern.TemplateEstimatedMinutes = dto.TemplateEstimatedMinutes;
        pattern.TemplateIsNextAction = dto.TemplateIsNextAction;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Recurrence pattern {Id} updated successfully", id);
        return pattern;
    }

    public async Task UpdateFromSyncAsync(Guid id, UpdateRecurrencePatternFromSyncDto dto)
    {
        _logger.LogInformation("Updating recurrence pattern from sync: {Id}", id);

        var pattern = await _context.RecurrencePatterns.FindAsync(id);
        if (pattern == null)
        {
            _logger.LogInformation("Recurrence pattern {Id} not found, creating from sync", id);
            await CreateFromSyncAsync(dto);
            return;
        }

        ApplySyncFields(pattern, dto);
        if (dto.ModifiedAt.HasValue)
        {
            pattern.ModifiedAt = dto.ModifiedAt.Value;
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("Recurrence pattern {Id} updated from sync", id);
    }

    public async Task DeactivateAsync(Guid id)
    {
        _logger.LogInformation("Deactivating recurrence pattern {Id}", id);

        var pattern = await _context.RecurrencePatterns.FindAsync(id);
        if (pattern == null)
        {
            throw new EntityNotFoundException("RecurrencePattern", id);
        }

        pattern.IsActive = false;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Recurrence pattern {Id} deactivated", id);
    }

    public async Task ReactivateAsync(Guid id)
    {
        _logger.LogInformation("Reactivating recurrence pattern {Id}", id);

        var pattern = await _context.RecurrencePatterns.FindAsync(id);
        if (pattern == null)
        {
            throw new EntityNotFoundException("RecurrencePattern", id);
        }

        pattern.IsActive = true;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Recurrence pattern {Id} reactivated", id);
    }

    public async Task DeleteAsync(Guid id)
    {
        _logger.LogInformation("Deleting recurrence pattern {Id}", id);

        var pattern = await _context.RecurrencePatterns.FindAsync(id);
        if (pattern == null)
        {
            throw new EntityNotFoundException("RecurrencePattern", id);
        }

        _context.RecurrencePatterns.Remove(pattern);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Recurrence pattern {Id} deleted", id);
    }

    private static void ApplySyncFields(RecurrencePattern pattern, CreateRecurrencePatternFromSyncDto dto)
    {
        pattern.Type = dto.Type;
        pattern.Frequency = dto.Frequency;
        pattern.FixedInterval = dto.FixedInterval;
        pattern.DaysOfWeek = dto.DaysOfWeek;
        pattern.DayOfMonth = dto.DayOfMonth;
        pattern.WeekOfMonth = dto.WeekOfMonth;
        pattern.MonthOfYear = dto.MonthOfYear;
        pattern.IntervalValue = dto.IntervalValue;
        pattern.IntervalUnit = dto.IntervalUnit;
        pattern.StartTime = dto.StartTime;
        pattern.EndDate = dto.EndDate;
        pattern.MaxOccurrences = dto.MaxOccurrences;
        pattern.OccurrenceCount = dto.OccurrenceCount;
        pattern.IsActive = dto.IsActive;
        pattern.CurrentActionItemId = dto.CurrentActionItemId;
        pattern.TemplateTitle = dto.TemplateTitle;
        pattern.TemplateDescription = dto.TemplateDescription;
        pattern.TemplateContextId = dto.TemplateContextId;
        pattern.TemplateProjectId = dto.TemplateProjectId;
        pattern.TemplatePriority = dto.TemplatePriority;
        pattern.TemplateEnergyLevel = dto.TemplateEnergyLevel;
        pattern.TemplateEstimatedMinutes = dto.TemplateEstimatedMinutes;
        pattern.TemplateIsNextAction = dto.TemplateIsNextAction;
    }
}
