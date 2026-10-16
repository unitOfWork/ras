using Microsoft.Extensions.Options;
using Ras.Application.Features.Doors.Models;
using Ras.Application.Features.Doors.Ports;
using Ras.Domain.Common;

namespace Ras.Infrastructure.Locks;

/// <summary>
/// Stands in for the vendor's lock API: simulates the network delay, and a lock whose id starts with
/// <c>lock-offline</c> never answers (the demo's server room uses one to produce a <c>failed</c> event).
/// </summary>
internal sealed class SimulatedLockGateway(IOptions<LockOptions> options) : ILockGateway
{
    private const string OfflineLockPrefix = "lock-offline";

    private readonly LockOptions _options = options.Value;

    // No retry and no Polly on purpose: opening a door isn't safe to repeat (see ILockGateway).
    public async Task<Result> OpenAsync(string lockId, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));

        // An offline lock never answers: only the timeout ends the wait.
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
