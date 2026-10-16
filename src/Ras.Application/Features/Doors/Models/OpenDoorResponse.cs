namespace Ras.Application.Features.Doors.Models;

/// <summary>
/// The access event a successful open recorded.
/// </summary>
public sealed record OpenDoorResponse(Guid DoorId, string Outcome, DateTimeOffset OccurredAt);
