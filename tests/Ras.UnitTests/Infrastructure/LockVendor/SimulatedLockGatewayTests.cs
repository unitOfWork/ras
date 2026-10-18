using Microsoft.Extensions.Options;
using Ras.Application.Features.Doors.Models;
using Ras.Infrastructure.LockVendor;
using Xunit;

namespace Ras.UnitTests.Infrastructure.LockVendor;

public class SimulatedLockGatewayTests
{
    [Fact]
    public async Task OpenAsync_NormalLock_Succeeds()
    {
        var result = await CreateGateway(latencyMs: 0, timeoutSeconds: 1).OpenAsync("lock-main-01", CancellationToken.None);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task OpenAsync_OfflineLock_ReturnsUnreachable()
    {
        var result = await CreateGateway(latencyMs: 0, timeoutSeconds: 1).OpenAsync("lock-offline-01", CancellationToken.None);

        Assert.Equal(LockErrors.Unreachable, result.Error);
    }

    [Fact]
    public async Task OpenAsync_LatencyLongerThanTimeout_ReturnsUnreachable()
    {
        var result = await CreateGateway(latencyMs: 5_000, timeoutSeconds: 1).OpenAsync("lock-main-01", CancellationToken.None);

        Assert.Equal(LockErrors.Unreachable, result.Error);
    }

    private static SimulatedLockGateway CreateGateway(int latencyMs, int timeoutSeconds) =>
        new(Options.Create(new LockOptions { SimulatedLatencyMs = latencyMs, TimeoutSeconds = timeoutSeconds }));
}
