namespace Ras.Domain.Events.Models;

/// <summary>
/// Result of an attempt to open a door: granted, denied by access rules, or failed at the lock.
/// </summary>
public enum EventOutcome { Granted, Denied, Failed }
