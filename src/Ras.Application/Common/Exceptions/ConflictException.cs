using Ras.Domain.Common;

namespace Ras.Application.Common.Exceptions;

/// <summary>
/// A save lost a race: another request changed the same row, or took a unique value after the handler checked it.
/// Becomes a 409 with <see cref="Error"/>, the same response as a failed <see cref="Result"/>.
/// </summary>
public sealed class ConflictException(Error error, Exception? innerException = null) : Exception(error.Message, innerException)
{
    public Error Error { get; } = error;
}
