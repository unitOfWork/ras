using Ras.Domain.AppRoles.Models;
using Ras.Domain.Common;

namespace Ras.Domain.Users.Models;

/// <summary>
/// Who the person is in the business: tenant, name, status and roles. How they log in (email, password) is in UserCredentials.
/// </summary>
public sealed class User : Entity
{
    private readonly List<UserAppRole> _appRoles = [];

    private User() { }

    public Guid TenantId { get; private set; }
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public SystemRole SystemRole { get; private set; }
    public UserStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public IReadOnlyCollection<UserAppRole> AppRoles => _appRoles.AsReadOnly();
    public IReadOnlyCollection<Guid> AppRoleIds => [.. _appRoles.Select(appRole => appRole.AppRoleId)];

    public static User Create(Guid tenantId, string firstName, string lastName, SystemRole systemRole, DateTimeOffset createdAt)
    {
        if (tenantId == Guid.Empty)
        {
            throw new DomainException("User tenant is required.");
        }

        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
        {
            throw new DomainException("User first and last name are required.");
        }

        if (!Enum.IsDefined(systemRole))
        {
            throw new DomainException($"Unknown system role '{systemRole}'.");
        }

        return new User
        {
            TenantId = tenantId,
            FirstName = firstName.Trim(),
            LastName = lastName.Trim(),
            SystemRole = systemRole,
            Status = UserStatus.Active,
            CreatedAt = createdAt,
            UpdatedAt = createdAt,
        };
    }

    public void Deactivate(DateTimeOffset now)
    {
        if (Status == UserStatus.Deactivated)
        {
            return;
        }

        Status = UserStatus.Deactivated;
        UpdatedAt = now;
    }

    public Result EnsureActive() => Status == UserStatus.Active ? Result.Success() : Result.Failure(UserErrors.Deactivated);

    public Result AssignRole(AppRole role)
    {
        if (role.TenantId != TenantId)
        {
            return Result.Failure(UserErrors.RoleNotFound);
        }

        if (!_appRoles.Any(appRole => appRole.AppRoleId == role.Id))
        {
            _appRoles.Add(new UserAppRole(Id, role.Id));
        }

        return Result.Success();
    }

    public void RemoveRole(Guid roleId) => _appRoles.RemoveAll(appRole => appRole.AppRoleId == roleId);
}
