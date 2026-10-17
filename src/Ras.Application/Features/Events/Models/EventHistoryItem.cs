namespace Ras.Application.Features.Events.Models;

/// <summary>
/// One access event with the names of its door and user, so a history screen needs no further lookups.
/// </summary>
public sealed record EventHistoryItem(
    Guid Id,
    DateTimeOffset OccurredAt,
    string Outcome,
    Guid DoorId,
    string DoorName,
    Guid UserId,
    string UserFirstName,
    string UserLastName);
