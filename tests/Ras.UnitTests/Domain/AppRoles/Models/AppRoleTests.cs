using Ras.Domain.AppRoles.Models;
using Ras.Domain.Doors.Models;
using Xunit;

namespace Ras.UnitTests.Domain.AppRoles.Models;

public class AppRoleTests
{
    private static readonly DateTimeOffset _fixedTime = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly Guid _tenantId = Guid.CreateVersion7();

    [Fact]
    public void AttachDoor_SameDoorTwice_AttachesItOnce()
    {
        var role = CreateRole();
        var door = Door.Create(_tenantId, "Main entrance", _fixedTime);

        role.AttachDoor(door);
        var result = role.AttachDoor(door);

        Assert.True(result.IsSuccess);
        Assert.Single(role.DoorIds);
    }

    [Fact]
    public void AttachDoor_DoorFromAnotherTenant_FailsWithDoorInOtherTenantAndIsNotAttached()
    {
        // Another tenant's door must look like it doesn't exist.
        var role = CreateRole();
        var otherTenantDoor = Door.Create(Guid.CreateVersion7(), "Main entrance", _fixedTime);

        var result = role.AttachDoor(otherTenantDoor);

        Assert.Equal(AppRoleErrors.DoorInOtherTenant, result.Error);
        Assert.Empty(role.DoorIds);
    }

    [Fact]
    public void AttachDoor_DeletedDoor_FailsWithDeletedAndIsNotAttached()
    {
        var role = CreateRole();
        var door = Door.Create(_tenantId, "Storage room", _fixedTime);
        door.SoftDelete(_fixedTime);

        var result = role.AttachDoor(door);

        Assert.Equal(DoorErrors.Deleted, result.Error);
        Assert.Empty(role.DoorIds);
    }

    private AppRole CreateRole() => AppRole.Create(_tenantId, "Staff", null, _fixedTime);
}
