using Ras.Domain.AppRoles;
using Ras.Domain.Users;
using Xunit;

namespace Ras.UnitTests.Domain.Users;

public class UserTests
{
    private static readonly DateTimeOffset _fixedTime = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly Guid _tenantId = Guid.CreateVersion7();

    [Fact]
    public void Create_EmailWithCapitalsAndSpaces_IsStoredLowercaseAndTrimmed()
    {
        var user = User.Create(_tenantId, "  Jane.Doe@Example.COM ", "hash", "Jane", "Doe", SystemRole.Employee, _fixedTime);

        Assert.Equal("jane.doe@example.com", user.Email);
    }

    [Fact]
    public void AssignRole_SameRoleTwice_AssignsItOnce()
    {
        var user = CreateUser();
        var role = AppRole.Create(_tenantId, "Staff", null, _fixedTime);

        user.AssignRole(role);
        var result = user.AssignRole(role);

        Assert.True(result.IsSuccess);
        Assert.Single(user.AppRoleIds);
    }

    [Fact]
    public void AssignRole_RoleFromAnotherTenant_FailsWithRoleNotFoundAndIsNotAssigned()
    {
        // Another tenant's role must look like it doesn't exist.
        var user = CreateUser();
        var otherTenantRole = AppRole.Create(Guid.CreateVersion7(), "Management", null, _fixedTime);

        var result = user.AssignRole(otherTenantRole);

        Assert.Equal(UserErrors.RoleNotFound, result.Error);
        Assert.Empty(user.AppRoleIds);
    }

    [Fact]
    public void RemoveRole_AssignedRole_RemovesIt()
    {
        var user = CreateUser();
        var role = AppRole.Create(_tenantId, "Staff", null, _fixedTime);
        user.AssignRole(role);

        user.RemoveRole(role.Id);

        Assert.Empty(user.AppRoleIds);
    }

    [Fact]
    public void Deactivate_ActiveUser_MakesEnsureActiveFail()
    {
        var user = CreateUser();

        user.Deactivate(_fixedTime);

        Assert.Equal(UserStatus.Deactivated, user.Status);
        Assert.Equal(UserErrors.Deactivated, user.EnsureActive().Error);
    }

    [Fact]
    public void Deactivate_AlreadyDeactivated_KeepsFirstTimestamp()
    {
        var user = CreateUser();
        user.Deactivate(_fixedTime);

        user.Deactivate(_fixedTime.AddHours(1));

        Assert.Equal(_fixedTime, user.UpdatedAt);
    }

    private User CreateUser() =>
        User.Create(_tenantId, "jane@example.com", "hash", "Jane", "Doe", SystemRole.Employee, _fixedTime);
}
