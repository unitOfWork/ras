using Ras.Domain.Common;
using Ras.Domain.Doors.Models;

namespace Ras.Domain.AppRoles.Models;

/// <summary>
/// A role defined per tenant that grants access to a set of doors.
/// </summary>
public sealed class AppRole : Entity
{
    private readonly List<AppRoleDoor> _doors = [];

    private AppRole() { }

    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public IReadOnlyCollection<AppRoleDoor> Doors => _doors.AsReadOnly();
    public IReadOnlyCollection<Guid> DoorIds => [.. _doors.Select(appRoleDoor => appRoleDoor.DoorId)];

    public static AppRole Create(Guid tenantId, string name, string? description, DateTimeOffset createdAt)
    {
        if (tenantId == Guid.Empty)
        {
            throw new DomainException("App role tenant is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("App role name is required.");
        }

        return new AppRole
        {
            TenantId = tenantId,
            Name = name.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            CreatedAt = createdAt,
        };
    }

    public Result AttachDoor(Door door)
    {
        if (door.TenantId != TenantId)
        {
            return Result.Failure(AppRoleErrors.DoorInOtherTenant);
        }

        if (door.IsDeleted)
        {
            return Result.Failure(DoorErrors.Deleted);
        }

        if (!_doors.Any(appRoleDoor => appRoleDoor.DoorId == door.Id))
        {
            _doors.Add(new AppRoleDoor(Id, door.Id));
        }

        return Result.Success();
    }

    public void DetachDoor(Guid doorId) => _doors.RemoveAll(appRoleDoor => appRoleDoor.DoorId == doorId);
}
