using Ras.Domain.AppRoles.Models;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;

namespace Ras.Domain.Doors.Models;

/// <summary>
/// A door of a tenant, opened remotely through the lock installed on it.
/// </summary>
public sealed class Door : Entity
{
    private Door() { }

    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? LockId { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public bool IsDeleted => DeletedAt is not null;

    public static Door Create(Guid tenantId, string name, DateTimeOffset createdAt, string? lockId = null)
    {
        if (tenantId == Guid.Empty)
        {
            throw new DomainException("Door tenant is required.");
        }

        EnsureValid(name, lockId);
        return new Door { TenantId = tenantId, Name = name.Trim(), LockId = lockId?.Trim(), CreatedAt = createdAt, UpdatedAt = createdAt };
    }

    public Result Update(string name, string? lockId, DateTimeOffset now)
    {
        EnsureValid(name, lockId);

        if (IsDeleted)
        {
            return Result.Failure(DoorErrors.Deleted);
        }

        Name = name.Trim();
        LockId = lockId?.Trim() ?? LockId;
        UpdatedAt = now;
        return Result.Success();
    }

    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            return;
        }

        DeletedAt = now;
        UpdatedAt = now;
    }

    public Result CanBeOpenedBy(User user, IEnumerable<AppRole> userRoles)
    {
        var userActive = user.EnsureActive();
        if (userActive.IsFailure)
        {
            return userActive;
        }

        if (user.TenantId != TenantId)
        {
            return Result.Failure(DoorErrors.NotFound);
        }

        if (IsDeleted)
        {
            return Result.Failure(DoorErrors.Deleted);
        }

        if (LockId is null)
        {
            return Result.Failure(DoorErrors.NoLockInstalled);
        }

        var canBeOpened = userRoles.Any(role => role.TenantId == user.TenantId && user.AppRoleIds.Contains(role.Id) && role.DoorIds.Contains(Id));
        return canBeOpened ? Result.Success() : Result.Failure(DoorErrors.AccessNotGranted);
    }

    private static void EnsureValid(string name, string? lockId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Door name is required.");
        }

        if (lockId is not null && string.IsNullOrWhiteSpace(lockId))
        {
            throw new DomainException("Lock id can't be blank.");
        }
    }
}
