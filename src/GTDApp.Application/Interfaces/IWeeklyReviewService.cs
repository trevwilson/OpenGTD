using GTDApp.Application.DTOs;

namespace GTDApp.Application.Interfaces;

/// <summary>
/// Service for managing weekly review data and operations.
/// </summary>
public interface IWeeklyReviewService
{
    /// <summary>
    /// Gets the complete weekly review summary with all review sections.
    /// </summary>
    Task<WeeklyReviewSummaryDto> GetReviewSummaryAsync();

    /// <summary>
    /// Gets projects that need attention during review.
    /// </summary>
    Task<List<ProjectReviewItemDto>> GetProjectsNeedingAttentionAsync();

    /// <summary>
    /// Marks the current review as complete, storing the completion timestamp.
    /// </summary>
    Task MarkReviewCompleteAsync();
}

