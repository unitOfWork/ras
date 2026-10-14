namespace Ras.Domain.Common;

/// <summary>
/// Thrown when a domain invariant is broken in a way only a bug can cause.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException()
    {
    }

    public DomainException(string message) : base(message)
    {
    }

    public DomainException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
