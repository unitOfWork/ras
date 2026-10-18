namespace Ras.Infrastructure.LockVendor;

/// <summary>
/// Settings for <see cref="SimulatedLockGateway"/>, bound from the <c>Locks</c> configuration section.
/// </summary>
internal sealed class LockOptions
{
    public const string SectionName = "Locks";

    public int SimulatedLatencyMs { get; set; } = 300;
    public int TimeoutSeconds { get; set; } = 5;
}
