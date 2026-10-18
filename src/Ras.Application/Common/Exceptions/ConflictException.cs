using Ras.Domain.Common;

namespace Ras.Application.Common.Exceptions;

/// <summary>
/// A concurrency issue that's a Infrastructure concern (not Domain concern).
/// </summary>
public sealed class ConflictException(Error error, Exception? innerException = null) : Exception(error.Message, innerException)
{
    public Error Error { get; } = error;
}
