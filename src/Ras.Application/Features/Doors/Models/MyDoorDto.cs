namespace Ras.Application.Features.Doors.Models;

/// <summary>
/// A door the caller can open. <see cref="HasLock"/> lets the app grey out a door that can't be opened yet.
/// </summary>
public sealed record MyDoorDto(Guid Id, string Name, bool HasLock);
