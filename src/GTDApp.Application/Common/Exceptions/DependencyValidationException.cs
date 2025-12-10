namespace GTDApp.Application.Common.Exceptions;

/// <summary>
/// Exception thrown when a dependency operation is invalid (e.g., circular dependency, self-dependency).
/// </summary>
public class DependencyValidationException : Exception
{
    public DependencyValidationException(string message) : base(message)
    {
    }

    public DependencyValidationException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

