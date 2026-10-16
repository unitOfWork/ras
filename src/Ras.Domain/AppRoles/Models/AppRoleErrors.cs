using Ras.Domain.Common;

namespace Ras.Domain.AppRoles.Models;

/// <summary>
/// Errors a request can cause on an <see cref="AppRole"/>.
/// </summary>
public static class AppRoleErrors
{
    public static readonly Error DoorInOtherTenant = Error.NotFound("AppRole.DoorInOtherTenant", "The door does not exist in this tenant.");
}
