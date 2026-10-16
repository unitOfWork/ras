using Ras.Domain.Common;

namespace Ras.Domain.Tenants.Models;

/// <summary>
/// A company using the system; every other entity belongs to exactly one tenant.
/// </summary>
public sealed class Tenant : Entity
{
    private Tenant() { }

    public string Name { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }

    public static Tenant Create(string name, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Tenant name is required.");
        }

        return new Tenant { Name = name.Trim(), CreatedAt = createdAt };
    }
}
