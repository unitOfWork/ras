namespace Ras.Domain.AppRoles.Models;

/// <summary>
/// Links an <see cref="AppRole"/> to a door it grants; created and removed only through the role.
/// </summary>
public sealed class AppRoleDoor
{
    internal AppRoleDoor(Guid appRoleId, Guid doorId)
    {
        AppRoleId = appRoleId;
        DoorId = doorId;
    }

    public Guid AppRoleId { get; private set; }
    public Guid DoorId { get; private set; }
}
