namespace Ras.Domain.Events.Models;

/// <summary>
/// Not really a domain concern, but the domain IRepository
/// </summary>
public sealed record EventHistoryFilter(Guid? DoorId, Guid? UserId, EventOutcome? Outcome, DateTimeOffset? From, DateTimeOffset? To);
