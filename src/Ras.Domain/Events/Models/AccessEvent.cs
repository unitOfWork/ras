using Ras.Domain.Common;

namespace Ras.Domain.Events.Models;

/// <summary>
/// An append-only record of one attempt by a user to open a door; it never changes after creation.
/// </summary>
public sealed class AccessEvent : Entity
{
    private AccessEvent() { }

    public Guid TenantId { get; private set; }
    public Guid DoorId { get; private set; }
    public Guid UserId { get; private set; }
    public EventOutcome Outcome { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }

    public static AccessEvent Granted(Guid tenantId, Guid doorId, Guid userId, DateTimeOffset occurredAt) =>
        Create(tenantId, doorId, userId, EventOutcome.Granted, occurredAt);

    public static AccessEvent Denied(Guid tenantId, Guid doorId, Guid userId, DateTimeOffset occurredAt) =>
        Create(tenantId, doorId, userId, EventOutcome.Denied, occurredAt);

    public static AccessEvent Failed(Guid tenantId, Guid doorId, Guid userId, DateTimeOffset occurredAt) =>
        Create(tenantId, doorId, userId, EventOutcome.Failed, occurredAt);

    private static AccessEvent Create(Guid tenantId, Guid doorId, Guid userId, EventOutcome outcome, DateTimeOffset occurredAt)
    {
        if (tenantId == Guid.Empty || doorId == Guid.Empty || userId == Guid.Empty)
        {
            throw new DomainException("Access event tenant, door and user are required.");
        }

        return new AccessEvent { TenantId = tenantId, DoorId = doorId, UserId = userId, Outcome = outcome, OccurredAt = occurredAt };
    }
}
