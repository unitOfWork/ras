using Ras.Domain.Common;

namespace Ras.Domain.AppRoles.Models;

/// <summary>
/// Errors a request can cause on an <see cref="AppRole"/>.
/// </summary>
public static class AppRoleErrors
{
    public static readonly Error DoorInOtherTenant = Error.NotFound("AppRole.DoorInOtherTenant", "The door does not exist in this tenant.");
    public static readonly Error NotFound = Error.NotFound("AppRole.NotFound", "The app role does not exist in this tenant.");
    public static readonly Error NameTaken = Error.Conflict("AppRole.NameTaken", "Another app role of this tenant already has this name.");
}
