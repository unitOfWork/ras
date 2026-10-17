using Ras.Domain.Events.Models;

namespace Ras.Application.Features.Events.Ports;

/// <summary>
/// Optional filters of the event history; a null field doesn't filter. <see cref="From"/> is inclusive, <see cref="To"/> exclusive.
/// </summary>
public sealed record EventHistoryFilter(Guid? DoorId, Guid? UserId, EventOutcome? Outcome, DateTimeOffset? From, DateTimeOffset? To);
