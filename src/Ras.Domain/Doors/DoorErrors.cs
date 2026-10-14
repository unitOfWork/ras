using Ras.Domain.Common;

namespace Ras.Domain.Doors;

/// <summary>
/// Errors a request can cause on a <see cref="Door"/>.
/// </summary>
public static class DoorErrors
{
    public static readonly Error Deleted = Error.NotFound("Door.Deleted", "The door has been deleted.");
    public static readonly Error NoLockInstalled = Error.Conflict("Door.NoLockInstalled", "The door has no lock installed.");
}
