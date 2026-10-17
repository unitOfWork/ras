namespace Ras.Application.Features.Doors.Models;

/// <summary>
/// A door as admins manage it.
/// </summary>
public sealed record DoorDto(Guid Id, string Name, string? LockId, DateTimeOffset CreatedAt);
