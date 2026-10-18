using Microsoft.Extensions.Options;
using Ras.Application.Features.Doors.Models;
using Ras.Application.Features.Doors.Ports;
using Ras.Domain.Common;

namespace Ras.Infrastructure.LockVendor;

/// <summary>
/// Simulates the behavior of a lock vendor's API.
/// Used in unit tests.
/// </summary>
internal sealed class SimulatedLockGateway(IOptions<LockOptions> options) : ILockGateway
{
    private const string OfflineLockPrefix = "lock-offline";

    private readonly LockOptions _options = options.Value;

    public async Task<Result> OpenAsync(string lockId, CancellationToken ct)
    {
        // Cancellation happens after timeout.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));

        // Simulated latency for online locks, infinite latency for offline locks.
        var latency = lockId.StartsWith(OfflineLockPrefix, StringComparison.Ordinal)
            ? Timeout.InfiniteTimeSpan
            : TimeSpan.FromMilliseconds(_options.SimulatedLatencyMs);

        try
        {
            await Task.Delay(latency, timeout.Token);
            return Result.Success();
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return Result.Failure(LockErrors.Unreachable);
        }
    }
}
