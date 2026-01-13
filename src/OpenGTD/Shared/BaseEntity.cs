using System.ComponentModel.DataAnnotations;

namespace OpenGTD.Shared;

/// <summary>
/// Base class for all entities providing common properties.
/// </summary>
public abstract class BaseEntity
{
    [Required]
    public Guid Id { get; set; }

    [Required]
    public DateTime CreatedAt { get; set; }

    public DateTime? ModifiedAt { get; set; }

    /// <summary>
    /// Reserved for future multi-user support.
    /// Currently nullable as this is a single-user application.
    /// </summary>
    public int? UserId { get; set; }
}
