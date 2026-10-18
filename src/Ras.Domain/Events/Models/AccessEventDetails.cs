namespace Ras.Domain.Events.Models;

/// <summary>
/// An access event with the names of its door and user, read for the event history.
/// </summary>
public sealed record AccessEventDetails(
    Guid Id, DateTimeOffset OccurredAt, EventOutcome Outcome, Guid DoorId, string DoorName, Guid UserId, string UserFirstName, string UserLastName);
