using Ras.Domain.Common;

namespace Ras.Application.Features.Doors.Ports;

/// <summary>
/// Talks to the physical lock. One attempt only: opening a door isn't safe to repeat automatically
/// (the first command may have worked and only the answer was lost).
/// </summary>
public interface ILockGateway
{
    /// <summary>Success means the lock confirmed it opened; otherwise <see cref="Models.LockErrors.Unreachable"/>.</summary>
    Task<Result> OpenAsync(string lockId, CancellationToken ct);
}
