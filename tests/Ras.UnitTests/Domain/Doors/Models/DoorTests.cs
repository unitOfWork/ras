using Ras.Domain.AppRoles.Models;
using Ras.Domain.Doors.Models;
using Ras.Domain.Users.Models;
using Xunit;

namespace Ras.UnitTests.Domain.Doors.Models;

public class DoorTests
{
    private static readonly DateTimeOffset _createdAt = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly Guid _tenantId = Guid.CreateVersion7();

    [Fact]
    public void Update_DeletedDoor_FailsWithDeletedAndKeepsNameAndLock()
    {
        var door = Door.Create(Guid.CreateVersion7(), "Main entrance", _createdAt, "lock-main-01");
        door.SoftDelete(_createdAt.AddDays(1));

        var result = door.Update("Lobby", "lock-lobby-01", _createdAt.AddDays(2));

        Assert.Equal(DoorErrors.Deleted, result.Error);
        Assert.Equal(("Main entrance", "lock-main-01"), (door.Name, door.LockId));
    }

    [Fact]
    public void Update_NullLock_KeepsTheCurrentLock()
    {
        var door = Door.Create(Guid.CreateVersion7(), "Main entrance", _createdAt, "lock-main-01");

        door.Update("Lobby", null, _createdAt.AddDays(1));

        Assert.Equal(("Lobby", "lock-main-01"), (door.Name, door.LockId));
    }

    [Fact]
    public void Delete_Twice_KeepsTheFirstDeletionTime()
    {
        var door = Door.Create(Guid.CreateVersion7(), "Main entrance", _createdAt);
        door.SoftDelete(_createdAt.AddDays(1));

        door.SoftDelete(_createdAt.AddDays(2));

        Assert.Equal(_createdAt.AddDays(1), door.DeletedAt);
    }

    [Fact]
    public void CanBeOpenedBy_ActiveUserWithRoleGrantingDoor_Succeeds()
    {
        var door = CreateDoorWithLock(_tenantId);
        var role = CreateRoleGranting(door);
        var user = CreateUserWith(role);

        var result = door.CanBeOpenedBy(user, [role]);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void CanBeOpenedBy_DeactivatedUser_FailsWithDeactivated()
    {
        var door = CreateDoorWithLock(_tenantId);
        var role = CreateRoleGranting(door);
        var user = CreateUserWith(role);
        user.Deactivate(_createdAt);

        var result = door.CanBeOpenedBy(user, [role]);

        Assert.Equal(UserErrors.Deactivated, result.Error);
    }

    [Fact]
    public void CanBeOpenedBy_DoorInAnotherTenant_FailsWithNotFound()
    {
        var role = CreateRoleGranting(CreateDoorWithLock(_tenantId));
        var user = CreateUserWith(role);
        var otherTenantDoor = CreateDoorWithLock(Guid.CreateVersion7());

        var result = otherTenantDoor.CanBeOpenedBy(user, [role]);

        Assert.Equal(DoorErrors.NotFound, result.Error);
    }

    [Fact]
    public void CanBeOpenedBy_DeletedDoor_FailsWithDeleted()
    {
        var door = CreateDoorWithLock(_tenantId);
        var role = CreateRoleGranting(door);
        var user = CreateUserWith(role);
        door.SoftDelete(_createdAt);

        var result = door.CanBeOpenedBy(user, [role]);

        Assert.Equal(DoorErrors.Deleted, result.Error);
    }

    [Fact]
    public void CanBeOpenedBy_DoorWithoutLock_FailsWithNoLockInstalled()
    {
        var door = Door.Create(_tenantId, "Storage room", _createdAt);
        var role = CreateRoleGranting(door);
        var user = CreateUserWith(role);

        var result = door.CanBeOpenedBy(user, [role]);

        Assert.Equal(DoorErrors.NoLockInstalled, result.Error);
    }

    [Fact]
    public void CanBeOpenedBy_NoRoleGrantsDoor_FailsWithAccessNotGranted()
    {
        var door = CreateDoorWithLock(_tenantId);
        var role = CreateRoleGranting(CreateDoorWithLock(_tenantId));
        var user = CreateUserWith(role);

        var result = door.CanBeOpenedBy(user, [role]);

        Assert.Equal(DoorErrors.AccessNotGranted, result.Error);
    }

    [Fact]
    public void CanBeOpenedBy_RoleNotAttachedToUser_FailsWithAccessNotGranted()
    {
        var door = CreateDoorWithLock(_tenantId);
        var unassignedRole = CreateRoleGranting(door);
        var user = CreateUserWith();

        var result = door.CanBeOpenedBy(user, [unassignedRole]);

        Assert.Equal(DoorErrors.AccessNotGranted, result.Error);
    }

    private static Door CreateDoorWithLock(Guid tenantId) => Door.Create(tenantId, "Main entrance", _createdAt, "lock-001");

    private AppRole CreateRoleGranting(Door door)
    {
        var role = AppRole.Create(_tenantId, "Office manager", null, _createdAt);
        Assert.True(role.AttachDoor(door).IsSuccess);
        return role;
    }

    private User CreateUserWith(params AppRole[] roles)
    {
        var user = User.Create(_tenantId, "Jane", "Doe", SystemRole.Employee, _createdAt);
        foreach (var role in roles)
        {
            Assert.True(user.AttachRole(role).IsSuccess);
        }

        return user;
    }
}
