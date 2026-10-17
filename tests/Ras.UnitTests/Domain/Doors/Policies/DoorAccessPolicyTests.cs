using Ras.Domain.AppRoles.Models;
using Ras.Domain.Doors.Models;
using Ras.Domain.Doors.Policies;
using Ras.Domain.Users.Models;
using Xunit;

namespace Ras.UnitTests.Domain.Doors.Policies;

public class DoorAccessPolicyTests
{
    private static readonly DateTimeOffset _fixedTime = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly Guid _tenantId = Guid.CreateVersion7();

    [Fact]
    public void CanOpen_ActiveUserWithRoleGrantingDoor_Succeeds()
    {
        var door = CreateDoorWithLock(_tenantId);
        var role = CreateRoleGranting(door);
        var user = CreateUserWith(role);

        var result = DoorAccessPolicy.CanOpen(user, door, [role]);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void CanOpen_DeactivatedUser_FailsWithDeactivated()
    {
        var door = CreateDoorWithLock(_tenantId);
        var role = CreateRoleGranting(door);
        var user = CreateUserWith(role);
        user.Deactivate(_fixedTime);

        var result = DoorAccessPolicy.CanOpen(user, door, [role]);

        Assert.Equal(UserErrors.Deactivated, result.Error);
    }

    [Fact]
    public void CanOpen_DoorInAnotherTenant_FailsWithNotFound()
    {
        var role = CreateRoleGranting(CreateDoorWithLock(_tenantId));
        var user = CreateUserWith(role);
        var otherTenantDoor = CreateDoorWithLock(Guid.CreateVersion7());

        var result = DoorAccessPolicy.CanOpen(user, otherTenantDoor, [role]);

        Assert.Equal(DoorErrors.NotFound, result.Error);
    }

    [Fact]
    public void CanOpen_DeletedDoor_FailsWithDeleted()
    {
        var door = CreateDoorWithLock(_tenantId);
        var role = CreateRoleGranting(door);
        var user = CreateUserWith(role);
        door.Delete(_fixedTime);

        var result = DoorAccessPolicy.CanOpen(user, door, [role]);

        Assert.Equal(DoorErrors.Deleted, result.Error);
    }

    [Fact]
    public void CanOpen_DoorWithoutLock_FailsWithNoLockInstalled()
    {
        var door = Door.Create(_tenantId, "Storage room", _fixedTime);
        var role = CreateRoleGranting(door);
        var user = CreateUserWith(role);

        var result = DoorAccessPolicy.CanOpen(user, door, [role]);

        Assert.Equal(DoorErrors.NoLockInstalled, result.Error);
    }

    [Fact]
    public void CanOpen_NoRoleGrantsDoor_FailsWithAccessNotGranted()
    {
        var door = CreateDoorWithLock(_tenantId);
        var role = CreateRoleGranting(CreateDoorWithLock(_tenantId));
        var user = CreateUserWith(role);

        var result = DoorAccessPolicy.CanOpen(user, door, [role]);

        Assert.Equal(DoorErrors.AccessNotGranted, result.Error);
    }

    [Fact]
    public void CanOpen_RoleNotAssignedToUser_FailsWithAccessNotGranted()
    {
        var door = CreateDoorWithLock(_tenantId);
        var unassignedRole = CreateRoleGranting(door);
        var user = CreateUserWith();

        var result = DoorAccessPolicy.CanOpen(user, door, [unassignedRole]);

        Assert.Equal(DoorErrors.AccessNotGranted, result.Error);
    }

    private static Door CreateDoorWithLock(Guid tenantId)
    {
        var door = Door.Create(tenantId, "Main entrance", _fixedTime);
        Assert.True(door.AssignLock("lock-001", _fixedTime).IsSuccess);
        return door;
    }

    private AppRole CreateRoleGranting(Door door)
    {
        var role = AppRole.Create(_tenantId, "Office manager", null, _fixedTime);
        Assert.True(role.AttachDoor(door).IsSuccess);
        return role;
    }

    private User CreateUserWith(params AppRole[] roles)
    {
        var user = User.Create(_tenantId, "Jane", "Doe", SystemRole.Employee, _fixedTime);
        foreach (var role in roles)
        {
            Assert.True(user.AssignRole(role).IsSuccess);
        }

        return user;
    }
}
