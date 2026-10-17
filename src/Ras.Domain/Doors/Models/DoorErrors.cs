using Ras.Domain.Common;

namespace Ras.Domain.Doors.Models;

/// <summary>
/// Errors a request can cause on a <see cref="Door"/>.
/// </summary>
public static class DoorErrors
{
    public static readonly Error NotFound = Error.NotFound("Door.NotFound", "The door does not exist in this tenant.");
    public static readonly Error AccessNotGranted = Error.Forbidden("Door.AccessNotGranted", "None of the user's app roles grants access to this door.");
    public static readonly Error Deleted = Error.NotFound("Door.Deleted", "The door has been deleted.");
    public static readonly Error NoLockInstalled = Error.Conflict("Door.NoLockInstalled", "The door has no lock installed.");
    public static readonly Error NameTaken = Error.Conflict("Door.NameTaken", "Another door of this tenant already has this name.");
    public static readonly Error LockInUse = Error.Conflict("Door.LockInUse", "This lock is already installed on another door.");
}
