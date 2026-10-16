using Ras.Domain.AppRoles.Models;
using Ras.Domain.Common;
using Ras.Domain.Doors.Models;
using Ras.Domain.Users.Models;

namespace Ras.Domain.Doors.Policies;

/// <summary>
/// Decides whether a user may open a door: the user is active, the door is in their tenant and can be opened,
/// and one of their app roles grants it.
/// </summary>
public static class DoorAccessPolicy
{
    public static Result CanOpen(User user, Door door, IEnumerable<AppRole> userRoles)
    {
        var userActive = user.EnsureActive();
        if (userActive.IsFailure)
        {
            return userActive;
        }

        if (door.TenantId != user.TenantId)
        {
            return Result.Failure(DoorErrors.NotFound);
        }

        var doorOpenable = door.EnsureCanBeOpened();
        if (doorOpenable.IsFailure)
        {
            return doorOpenable;
        }

        // Only count roles that are really the user's, so a caller passing the wrong roles can't grant access.
        var granted = userRoles.Any(role =>
            role.TenantId == user.TenantId && user.AppRoleIds.Contains(role.Id) && role.DoorIds.Contains(door.Id));

        return granted ? Result.Success() : Result.Failure(DoorErrors.AccessNotGranted);
    }
}
