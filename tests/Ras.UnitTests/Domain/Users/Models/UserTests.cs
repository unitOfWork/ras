using Ras.Domain.AppRoles.Models;
using Ras.Domain.Users.Models;
using Xunit;

namespace Ras.UnitTests.Domain.Users.Models;

public class UserTests
{
    private static readonly DateTimeOffset _fixedTime = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly Guid _tenantId = Guid.CreateVersion7();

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
        User.Create(_tenantId, "Jane", "Doe", SystemRole.Employee, _fixedTime);
}
