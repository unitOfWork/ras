using Ras.Domain.Common;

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

    public static Door Create(Guid tenantId, string name, DateTimeOffset createdAt)
    {
        if (tenantId == Guid.Empty)
        {
            throw new DomainException("Door tenant is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Door name is required.");
        }

        return new Door { TenantId = tenantId, Name = name.Trim(), CreatedAt = createdAt, UpdatedAt = createdAt };
    }

    public Result Rename(string name, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Door name is required.");
        }

        if (IsDeleted)
        {
            return Result.Failure(DoorErrors.Deleted);
        }

        Name = name.Trim();
        UpdatedAt = now;
        return Result.Success();
    }

    public Result AssignLock(string lockId, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(lockId))
        {
            throw new DomainException("Lock id is required.");
        }

        if (IsDeleted)
        {
            return Result.Failure(DoorErrors.Deleted);
        }

        LockId = lockId.Trim();
        UpdatedAt = now;
        return Result.Success();
    }

    public void Delete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            return;
        }

        DeletedAt = now;
        UpdatedAt = now;
    }

    public Result EnsureCanBeOpened()
    {
        if (IsDeleted)
        {
            return Result.Failure(DoorErrors.Deleted);
        }

        return LockId is null ? Result.Failure(DoorErrors.NoLockInstalled) : Result.Success();
    }
}
