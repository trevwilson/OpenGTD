using FluentValidation.Results;

namespace OpenGTD.Shared.Validation;

/// <summary>
/// Helper for converting FluentValidation errors to field-keyed dictionaries.
/// </summary>
public static class ValidationErrorHelper
{
    /// <summary>
    /// Converts validation failures to a dictionary keyed by property name.
    /// General/cross-field errors use empty string as key.
    /// </summary>
    public static Dictionary<string, List<string>> ToFieldErrors(
        IEnumerable<ValidationFailure> failures)
    {
        return failures
            .GroupBy(e => e.PropertyName ?? "")
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => e.ErrorMessage).ToList());
    }
}
