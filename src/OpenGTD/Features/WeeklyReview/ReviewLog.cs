using OpenGTD.Shared;

namespace OpenGTD.Features.WeeklyReview;

/// <summary>
/// Log entry for tracking weekly review completion.
/// </summary>
public class ReviewLog : BaseEntity
{
    /// <summary>
    /// Date when the review was completed.
    /// </summary>
    public DateTime ReviewDate { get; set; }
}
