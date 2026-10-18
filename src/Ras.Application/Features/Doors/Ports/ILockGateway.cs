using Ras.Domain.Common;

namespace Ras.Application.Features.Doors.Ports;

/// <summary>
/// Talks to the physical lock. One attempt only: opening a door isn't safe to repeat automatically
/// </summary>
public interface ILockGateway
{
    Task<Result> OpenAsync(string lockId, CancellationToken ct);
}
