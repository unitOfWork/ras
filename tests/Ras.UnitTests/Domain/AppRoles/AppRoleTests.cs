using Ras.Domain.AppRoles;
using Ras.Domain.Doors;
using Xunit;

namespace Ras.UnitTests.Domain.AppRoles;

public class AppRoleTests
{
    private static readonly DateTimeOffset _fixedTime = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly Guid _tenantId = Guid.CreateVersion7();

    [Fact]
    public void GrantDoor_SameDoorTwice_GrantsItOnce()
    {
        var role = CreateRole();
        var door = Door.Create(_tenantId, "Main entrance", _fixedTime);

        role.GrantDoor(door);
        var result = role.GrantDoor(door);

        Assert.True(result.IsSuccess);
        Assert.Single(role.DoorIds);
    }

    [Fact]
    public void GrantDoor_DoorFromAnotherTenant_FailsWithDoorInOtherTenantAndIsNotGranted()
    {
        // Another tenant's door must look like it doesn't exist.
        var role = CreateRole();
        var otherTenantDoor = Door.Create(Guid.CreateVersion7(), "Main entrance", _fixedTime);

        var result = role.GrantDoor(otherTenantDoor);

        Assert.Equal(AppRoleErrors.DoorInOtherTenant, result.Error);
        Assert.Empty(role.DoorIds);
    }

    [Fact]
    public void GrantDoor_DeletedDoor_FailsWithDeletedAndIsNotGranted()
    {
        var role = CreateRole();
        var door = Door.Create(_tenantId, "Storage room", _fixedTime);
        door.Delete(_fixedTime);

        var result = role.GrantDoor(door);

        Assert.Equal(DoorErrors.Deleted, result.Error);
        Assert.Empty(role.DoorIds);
    }

    [Fact]
    public void RevokeDoor_GrantedDoor_RemovesIt()
    {
        var role = CreateRole();
        var door = Door.Create(_tenantId, "Main entrance", _fixedTime);
        role.GrantDoor(door);

        role.RevokeDoor(door.Id);

        Assert.Empty(role.DoorIds);
    }

    private AppRole CreateRole() => AppRole.Create(_tenantId, "Staff", null, _fixedTime);
}
